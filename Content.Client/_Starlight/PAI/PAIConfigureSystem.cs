using Content.Client.Items.Systems;
using Content.Shared._Starlight.PAI;
using Content.Shared.Item;
using Content.Shared.PAI;
using Robust.Client.GameObjects;

namespace Content.Client._Starlight.PAI;

public sealed class PAIConfigureSystem : SharedPAIConfigureSystem
{
    [Dependency] private readonly SpriteSystem _sprite = default!;
    [Dependency] private readonly SharedPointLightSystem _pointLight = default!;
    [Dependency] private readonly ItemSystem _item = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PAIComponent, ComponentStartup>(OnComponentStartup);
        SubscribeLocalEvent<PAIComponent, AfterAutoHandleStateEvent>(OnAfterAutoState);
        SubscribeLocalEvent<PAIComponent, PAIColorChangedEvent>(OnColorChangedEvent);
    }

    private void OnAfterAutoState(Entity<PAIComponent> ent, ref AfterAutoHandleStateEvent args) =>
        RefreshScreenColor(ent);

    private void OnComponentStartup(EntityUid uid, PAIComponent paiComponent, ComponentStartup args) =>
        RefreshScreenColor((uid, paiComponent));

    private void OnColorChangedEvent(Entity<PAIComponent> ent, ref PAIColorChangedEvent args) =>
        RefreshScreenColor(ent);

    public void RefreshScreenColor(Entity<PAIComponent> ent)
    {
        if (TryComp<PAIHoloformProjectorComponent>(ent, out var holoformProjector))
        {
            if (holoformProjector.ActiveHoloform is { } holoform)
            {
                if (TryComp<PAIHoloformComponent>(holoform, out var holoformComponent))
                {
                    RefreshHoloformColor((holoform, holoformComponent));
                }
            }
        }

        if (TryComp<SpriteComponent>(ent, out var sprite))
        {
            if (_sprite.LayerMapTryGet((ent, sprite), "screen", out var layer, false))
            {
                _sprite.LayerSetColor((ent, sprite), layer, ent.Comp.PAIColor);
            }
        }
    }

    public void RefreshHoloformColor(Entity<PAIHoloformComponent> ent)
    {
        // it probably shouldn't work like this and instead should be set by the configure event?

        var color = Color.LimeGreen;
        if (ent.Comp.Projector is { } device && TryComp<PAIComponent>(device, out var paiComp))
            color = paiComp.PAIColor;

        if (TryComp<SpriteComponent>(ent, out var sprite))
        {
            if (_sprite.LayerMapTryGet((ent, sprite), "glow", out var layerGlow, false))
                _sprite.LayerSetColor((ent, sprite), layerGlow, color);
        }

        var parent = Transform(ent).ParentUid;
        if (parent.IsValid() && TryComp<SpriteComponent>(parent, out var parentSprite))
        {
            if (_sprite.LayerMapTryGet((parent, parentSprite), "inhand-left-1", out var leftGlowLayer, false))
                _sprite.LayerSetColor((parent, parentSprite), leftGlowLayer, color);

            if (_sprite.LayerMapTryGet((parent, parentSprite), "inhand-right-1", out var rightGlowLayer, false))
                _sprite.LayerSetColor((parent, parentSprite), rightGlowLayer, color);

            if (_sprite.LayerMapTryGet((parent, parentSprite), "head-1", out var headGlowLayer, false))
                _sprite.LayerSetColor((parent, parentSprite), headGlowLayer, color);
        }

        if (TryComp<PointLightComponent>(ent, out var light))
        {
            _pointLight.SetColor(ent, color, light);
        }

    }
}
