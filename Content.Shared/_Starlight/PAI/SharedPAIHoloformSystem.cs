using Content.Shared.Examine;
using Content.Shared.PAI;
using Robust.Shared.Network;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Dynamics.Joints;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;

namespace Content.Shared._Starlight.PAI;

public abstract partial class SharedPAIHoloformSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IPrototypeManager _prototype = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<PAIHoloformComponent, ExaminedEvent>(OnExamined);
        base.Initialize();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<PAIHoloformComponent, TransformComponent, PhysicsComponent>();
        while (query.MoveNext(out var holoUid, out var holoComp, out var holoTransform, out var holoPhysics))
        {
            if (holoComp.Projector is not { } device || !TryComp<PAIHoloformProjectorComponent>(device, out var projector))
            {
                continue;
            }

            if (projector.Anchor is not { } anchor || !Exists(anchor))
                continue;
            var deviceTransform = Transform(device);

            // not so sure about doing it like this. manual parenting
            var deviceCoords = _transform.GetMapCoordinates(deviceTransform);
            _transform.SetMapCoordinates(anchor, deviceCoords);


            var distance = (_transform.GetWorldPosition(deviceTransform) - _transform.GetWorldPosition(holoTransform)).Length();

            if (distance > projector.TetherRangeRetract)
            {
                if (_net.IsServer)
                {
                    RecallHoloform(device);
                    continue;
                }

                //_physics.SetLinearVelocity(holoUid, Vector2.Zero, body: holoPhysics);
                continue;
            }

            if (!TryComp<JointComponent>(holoUid, out var jointComp))
                continue;

            DistanceJoint? joint = null;
            // though there's only one, this is fine i think
            foreach (var j in jointComp.GetJoints.Values)
            {
                if (j is DistanceJoint dj && (dj.BodyAUid == projector.Anchor || dj.BodyBUid == projector.Anchor))
                {
                    joint = dj;
                    break;
                }
            }

            if (joint == null)
                continue;

            var shouldPull = distance > projector.TetherRangeFree;
            var targetStiffness = shouldPull ? projector.TetherPullStrength : 0f;
            var targetDamping = shouldPull ? 0.7f : 0f;
            var targetLength = shouldPull ? projector.TetherRangeFree : distance;

            var stiffnessChanged = !MathHelper.CloseTo(joint.Stiffness, targetStiffness);
            joint.MinLength = 0f;
            joint.MaxLength = projector.TetherRangeRetract + 1.5f;
            joint.Length = targetLength;
            joint.Stiffness = targetStiffness;
            joint.Damping = targetDamping;

            if (shouldPull)
            {
                _physics.WakeBody(holoUid, body: holoPhysics);
            }

            if (_net.IsServer && stiffnessChanged)
            {
                Dirty(holoUid, jointComp);
            }
        }
    }

    private void OnExamined(EntityUid uid, PAIHoloformComponent comp, ExaminedEvent args)
    {
        if (_prototype.TryIndex(comp.Holochassis, out var holochassis))
            args.PushMarkup(Loc.GetString("pai-holochassis-chassis-description", ("holochassis", Loc.GetString(holochassis.Name).ToLowerInvariant())));

        if (!args.IsInDetailsRange)
            return;

        if (TryComp<PAIComponent>(uid, out var pai) && pai.LastUser is { } owner)
            args.PushMarkup(Loc.GetString("pai-holochassis-inspect", ("owner", Name(owner))));
    }

    protected virtual void RecallHoloform(EntityUid deviceUid, PAIHoloformProjectorComponent? projector = null)
    {
        // to call on the server
    }

    protected virtual void OnHoloformStartup(EntityUid uid, PAIHoloformComponent comp, ComponentStartup args)
    {
        // and on the client
    }

    protected virtual void OnHoloformShutdown(EntityUid uid, PAIHoloformComponent comp, ComponentShutdown args)
    {

    }


}
