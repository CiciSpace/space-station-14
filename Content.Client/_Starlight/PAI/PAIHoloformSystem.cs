using System.Numerics;
using Content.Client._Starfall.Particles;
using Content.Client.Hands.Systems;
using Content.Shared._Starfall.Particles;
using Content.Shared._Starlight.PAI;
using Content.Shared.Clothing;
using Content.Shared.Clothing.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Item;
using Content.Shared.Movement.Components;
using Content.Shared.PAI;
using Content.Shared.Rotation;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Starlight.PAI;

public sealed partial class PAIHoloformSystem : SharedPAIHoloformSystem
{
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private ParticleSystem _particles = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IEyeManager _eye = default!;
    [Dependency] private PAIConfigureSystem _paiConfigure = default!; // well, this works? i don't like this solution that much either
    [Dependency] private IResourceCache _resourceCache = default!;
    [Dependency] private AppearanceSystem _appearance = default!;
    [Dependency] private SharedItemSystem _item = default!;
    //[Dependency] private ClothingSystem _clothing = default!;
    [Dependency] private InventorySystem _inventory = default!;
    //[Dependency] private readonly HandsSystem _hands = default!;

    private readonly Dictionary<EntityUid, ActiveEmitter> _emitters = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PAIHoloformComponent, ComponentStartup>(OnHoloformStartupClient);
        SubscribeLocalEvent<PAIHoloformComponent, ComponentShutdown>(OnHoloformShutdownClient);
        SubscribeLocalEvent<PAIHoloformComponent, AfterAutoHandleStateEvent>(OnHoloformAfterAutoState);
        SubscribeLocalEvent<PAIHoloformComponent, AppearanceChangeEvent>(OnHoloformAppearanceChange);

        // there's no projector system, so this is fine here i'd imagine
        SubscribeLocalEvent<PAIHoloformProjectorComponent, AfterAutoHandleStateEvent>(OnProjectorAfterAutoState);

        // head and hands coloration. aaaaaaaaaaaaaaaaaaaaaaagh
        SubscribeLocalEvent<EquipmentVisualsUpdatedEvent>(OnEquipmentVisualsUpdated);
        SubscribeLocalEvent<ContainerManagerComponent, EntInsertedIntoContainerMessage>(
            OnContainerInserted,
            after: [typeof(HandsSystem)]);
    }

    private void OnContainerInserted(EntityUid uid, ContainerManagerComponent comp, EntInsertedIntoContainerMessage args)
    {
        if (TryComp<PAIHoloformComponent>(args.Entity, out var holoformComp))
        {
            _paiConfigure.RefreshHoloformColor((args.Entity, holoformComp));
        }
    }

    private void OnEquipmentVisualsUpdated(EquipmentVisualsUpdatedEvent args)
    {
        if (!TryComp<InventoryComponent>(args.Equipee, out var inv))
            return;

        if (_inventory.TryGetSlotEntity(args.Equipee, "head", out var headItem, inv) &&
            TryComp<PAIHoloformComponent>(headItem, out var holoformComp))
        {
            _paiConfigure.RefreshHoloformColor((headItem.Value, holoformComp));
        }
    }

    private void OnHoloformAppearanceChange(EntityUid uid, PAIHoloformComponent comp, ref AppearanceChangeEvent args)
    {
        _paiConfigure.RefreshHoloformColor((uid, comp));
        RefreshHoloformLayers(uid, comp);
    }

    private void OnHoloformAfterAutoState(EntityUid uid, PAIHoloformComponent comp, ref AfterAutoHandleStateEvent args)
    {
        RefreshHoloformVisuals(uid, comp);
        _paiConfigure.RefreshHoloformColor((uid, comp));

    }

    private void OnProjectorAfterAutoState(EntityUid uid, PAIHoloformProjectorComponent comp, ref AfterAutoHandleStateEvent args)
    {
        if (comp.ActiveHoloform is not { } holoform ||
            !TryComp<PAIHoloformComponent>(holoform, out var holoformComp))
        {
            return;
        }
        if (holoformComp.Holochassis != comp.Holochassis)
        {
            holoformComp.Holochassis = comp.Holochassis;
            var color = Color.LimeGreen;
            if (TryComp<PAIComponent>(uid, out var paiComp))
                color = paiComp.PAIColor;
            _particles.SpawnEffect("PAIHoloformSpawn", _transform.GetMapCoordinates(holoform), colorOverride: color);
            RefreshHoloformVisuals(holoform, holoformComp);
        }

    }

    private void OnHoloformStartupClient(EntityUid uid, PAIHoloformComponent comp, ComponentStartup args)
    {
        _paiConfigure.RefreshHoloformColor((uid, comp));
        var holoformCoords = _transform.GetMapCoordinates(uid);

        var emitter = _particles.SpawnEffect("PAIHoloformTether", holoformCoords, attachedEntity: uid);
        if (emitter != null)
            _emitters[uid] = emitter;

        var color = Color.LimeGreen;
        if (comp.Projector is { } device)
        {
            if (TryComp<PAIComponent>(device, out var paiComp))
                color = paiComp.PAIColor;
            var deviceEmitter = _particles.SpawnEffect("PAIHoloformTether", _transform.GetMapCoordinates(device), attachedEntity: device);
            if (deviceEmitter != null)
                _emitters[device] = deviceEmitter;
        }

        _particles.SpawnEffect("PAIHoloformSpawn", holoformCoords, colorOverride: color);

    }

    private void OnHoloformShutdownClient(EntityUid uid, PAIHoloformComponent comp, ComponentShutdown args)
    {
        var color = Color.LimeGreen;
        if (comp.Projector is { } device)
        {
            if (TryComp<PAIComponent>(device, out var paiComp))
                color = paiComp.PAIColor;
            if (_emitters.Remove(device, out var deviceEmitter))
                _particles.RemoveParticle(deviceEmitter);
        }

        if (_emitters.Remove(uid, out var emitter))
        {
            _particles.SpawnEffect("PAIHoloformSpawn", emitter.MapCoords, colorOverride: color);
            _particles.RemoveParticle(emitter);
        }

    }

    private void RefreshHoloformVisuals(EntityUid uid, PAIHoloformComponent comp)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite))
            return;

        if (!_prototype.TryIndex(comp.Holochassis, out var holochassis))
            return;

        RefreshHoloformLayers(uid, comp);

        // so maybe they all should be in one giant rsi? i dunno, borgs kinda do this
        var rsiPath = new ResPath("/Textures") / holochassis.Sprite;
        if (!_resourceCache.TryGetResource<RSIResource>(rsiPath, out var rsiRes))
            return;

        _sprite.SetBaseRsi((uid, sprite), rsiRes.RSI); // i can just do this instead of layers now that they are standard

        if (TryComp<ItemComponent>(uid, out var item))
        {
            _item.VisualsChanged(uid);
        }

        _paiConfigure.RefreshHoloformColor((uid, comp));
    }

    // so this weird thing is to stop the different things setting layers from fighting with eachother....
    // also, having a walk state and being set to an rsi without one is not good
    private void RefreshHoloformLayers(EntityUid uid, PAIHoloformComponent comp)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite))
            return;
        if (!_prototype.TryIndex(comp.Holochassis, out var holochassis))
            return;
        if (!TryComp<SpriteMovementComponent>(uid, out var movement))
            return;

        // we don't want to walk when resting
        var isVertical = !_appearance.TryGetData<RotationState>(uid, RotationVisuals.RotationState, out var rotationState)
            || rotationState == RotationState.Vertical;

        if (holochassis.HasWalk && isVertical)
        {
            movement.NoMovementLayers["base"] = new PrototypeLayerData { State = "holochassis" };
            movement.NoMovementLayers["glow"] = new PrototypeLayerData { State = "holochassis-glow" };

            movement.MovementLayers["base"] = new PrototypeLayerData { State = "holochassis-walk" };
            movement.MovementLayers["glow"] = new PrototypeLayerData { State = "holochassis-walk-glow" };

            // DO walk if that should be happening
            if (movement.IsMoving)
            {
                if (_sprite.LayerMapTryGet((uid, sprite), "base", out var baseLayer, false))
                    _sprite.LayerSetRsiState((uid, sprite), baseLayer, "holochassis-walk");

                if (_sprite.LayerMapTryGet((uid, sprite), "glow", out var glowLayer, false))
                    _sprite.LayerSetRsiState((uid, sprite), glowLayer, "holochassis-walk-glow");
            }
        }
        else
        {
            movement.MovementLayers.Clear();
            movement.NoMovementLayers.Clear();

            if (isVertical)
            {
                // forcefully set away from the walking state if the holochassis shouldn't have it
                if (_sprite.LayerMapTryGet((uid, sprite), "base", out var baseLayer, false) &&
                    _sprite.LayerGetRsiState((uid, sprite), baseLayer).Name == "holochassis-walk")
                {
                    _sprite.LayerSetRsiState((uid, sprite), baseLayer, "holochassis");
                }

                if (_sprite.LayerMapTryGet((uid, sprite), "glow", out var glowLayer, false) &&
                    _sprite.LayerGetRsiState((uid, sprite), glowLayer).Name == "holochassis-walk-glow")
                {
                    _sprite.LayerSetRsiState((uid, sprite), glowLayer, "holochassis-glow");
                }
            }
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        foreach (var (holoUid, emitter) in _emitters)
        {
            if (!TryComp<PAIHoloformComponent>(holoUid, out var holoformComp) ||
                holoformComp.Projector is not { } device ||
                !TryComp<PAIHoloformProjectorComponent>(device, out var projector))
            {
                continue;
            }

            var holochassisTransform = Transform(holoUid);
            var deviceTransform = Transform(device);

            var holoPos = _transform.GetWorldPosition(holochassisTransform);
            var devicePos = _transform.GetWorldPosition(deviceTransform);
            var delta = devicePos - holoPos;
            var distance = delta.Length();
            var emitAngle = new Vector2(delta.Y, delta.X).ToAngle() - _eye.CurrentEye.Rotation;
            var reverseAngle = new Vector2(-delta.Y, -delta.X).ToAngle() - _eye.CurrentEye.Rotation;

            var color = Color.LimeGreen;
            if (TryComp<PAIComponent>(device, out var paiComp))
                color = paiComp.PAIColor;

            var tension = Math.Clamp(
                (distance - projector.TetherRangeFree * 0.4f) /
                Math.Max(0.1f, projector.TetherRangeRetract - projector.TetherRangeFree * 0.4f),
                0.2f,
                .6f);

            var travelSpeed = MathHelper.Lerp(0.05f, 2f, tension);
            var travelLifetime = Math.Clamp(distance / travelSpeed, 0.15f, 16f);
            var startColor = color.WithAlpha(MathHelper.Lerp(0.15f, 0.75f, tension));
            var endColor = color.WithAlpha(0f);
            var emissionRate = MathHelper.Lerp(1f, 3f, tension);
            var lifetime = TimeSpan.FromSeconds(travelLifetime);

            emitter.Overrides = new ParticleRuntimeOverrides
            {
                StartColor = startColor,
                EndColor = endColor,
                EmissionRate = emissionRate,
                Lifetime = lifetime,
                Speed = travelSpeed,
                EmitAngle = emitAngle
            };

            if (_emitters.TryGetValue(device, out var deviceEmitter))
            {
                deviceEmitter.Overrides = new ParticleRuntimeOverrides
                {
                    StartColor = startColor,
                    EndColor = endColor,
                    EmissionRate = emissionRate,
                    Lifetime = lifetime,
                    Speed = travelSpeed,
                    EmitAngle = reverseAngle
                };
            }
        }
    }
}
