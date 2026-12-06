using System.Numerics;
using Content.Client._Starfall.Particles;
using Content.Shared._Starfall.Particles;
using Content.Shared._Starlight.PAI;
using Content.Shared.PAI;
using Robust.Client.Graphics;

namespace Content.Client._Starlight.PAI;

public sealed class PAIHoloformSystem : SharedPAIHoloformSystem
{
    [Dependency] private readonly ParticleSystem _particles = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly IEyeManager _eye = default!;

    private readonly Dictionary<EntityUid, ActiveEmitter> _emitters = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PAIHoloformComponent, ComponentInit>(OnHoloformInit); // so this might be init instead of startup because i was already subscribed........ :fearful:
        // i'll need to pull from the same one, maybe when i get to a broader scope pai system
        SubscribeLocalEvent<PAIHoloformComponent, ComponentShutdown>(OnHoloformShutdown);
    }

    private void OnHoloformInit(EntityUid uid, PAIHoloformComponent comp, ComponentInit args)
    {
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

    private void OnHoloformShutdown(EntityUid uid, PAIHoloformComponent comp, ComponentShutdown args)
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

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        foreach (var (holoUid, emitter) in _emitters)
        {
            if (!TryComp<PAIHoloformComponent>(holoUid, out var holoComp) ||
                !TryComp<TransformComponent>(holoUid, out var holoXform) ||
                holoComp.Projector is not { } device ||
                !TryComp<PAIHoloformProjectorComponent>(device, out var projector) ||
                !TryComp<TransformComponent>(device, out var deviceXform))
            {
                continue;
            }

            var holoPos = _transform.GetWorldPosition(holoXform);
            var devicePos = _transform.GetWorldPosition(deviceXform);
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
