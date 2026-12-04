using System.Numerics;
using Content.Client._Starfall.Particles;
using Content.Shared._Starfall.Particles;
using Content.Shared._Starlight.PAI;
using Content.Shared.PAI;

namespace Content.Client._Starlight.PAI;

public sealed class PAIHoloformSystem : SharedPAIHoloformSystem
{
    [Dependency] private readonly ParticleSystem _particles = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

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
        var emitter = _particles.SpawnEffect("PAIHoloformTether", _transform.GetMapCoordinates(uid), attachedEntity: uid);
        if (emitter != null)
        {
            _emitters[uid] = emitter;
        }
    }

    private void OnHoloformShutdown(EntityUid uid, PAIHoloformComponent comp, ComponentShutdown args)
    {
        if (_emitters.Remove(uid, out var emitter))
        {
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

            var color = Color.LimeGreen;
            if (TryComp<PAIComponent>(device, out var paiComp))
                color = paiComp.PAIColor;

            var tension = Math.Clamp(
                (distance - projector.TetherRangeFree * 0.4f) /
                Math.Max(0.1f, projector.TetherRangeRetract - projector.TetherRangeFree * 0.4f),
                0f,
                1f);

            var travelSpeed = 2.5f; // dynamic later or it gets yml'd
            var travelLifetime = Math.Clamp(distance / travelSpeed, 0.15f, 4f);

            emitter.Overrides = new ParticleRuntimeOverrides
            {
                StartColor = color.WithAlpha(MathHelper.Lerp(0.15f, 0.75f, tension)),
                EndColor = color.WithAlpha(0f),
                EmissionRate = MathHelper.Lerp(3f, 18f, tension),
                Lifetime = TimeSpan.FromSeconds(travelLifetime),
                Speed =  travelSpeed,
                EmitAngle = MathF.Atan2(delta.X,  delta.Y)
            };
        }
    }
}
