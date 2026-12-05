using System.Numerics;
using Content.Shared.Holopad;
using Content.Shared.Movement.Systems;
using Robust.Shared.Network;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Dynamics.Joints;
using Robust.Shared.Physics.Systems;

namespace Content.Shared._Starlight.PAI;

public abstract partial class SharedPAIHoloformSystem : EntitySystem
{
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<PAIHoloformComponent, TransformComponent, PhysicsComponent>();
        while (query.MoveNext(out var holoUid, out var holoComp, out var holoXform, out var holoPhysics))
        {
            if (holoComp.Projector is not { } device ||
                !TryComp<PAIHoloformProjectorComponent>(device, out var projector) ||
                !TryComp<TransformComponent>(device, out var deviceXform))
            {
                continue;
            }

            if (projector.Anchor is not { } anchor || !Exists(anchor))
                continue;
            // not so sure about doing it like this. manual parenting
            var deviceCoords = _transform.GetMapCoordinates(deviceXform);
            _transform.SetMapCoordinates(anchor, deviceCoords);


            var distance = (_transform.GetWorldPosition(deviceXform) - _transform.GetWorldPosition(holoXform)).Length();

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
