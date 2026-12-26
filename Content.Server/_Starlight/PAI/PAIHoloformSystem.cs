using System.Linq;
using Content.Server.Actions;
using Content.Server.Ghost.Roles;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Mind;
using Content.Shared._Starlight.Language.Components;
using Content.Shared._Starlight.PAI;
using Content.Shared._Starlight.TextToSpeech;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Rotation;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server._Starlight.PAI;

public sealed partial class PAIHoloformSystem : SharedPAIHoloformSystem
{
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private ActionsSystem _actions = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedJointSystem _joints = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ToggleableGhostRoleSystem _togglableGhostRole = default!;

    public override void Initialize()
    {
        base.Initialize();


        SubscribeLocalEvent<PAIHoloformProjectorComponent, MapInitEvent>(OnMapInitEvent);
        SubscribeLocalEvent<PAIHoloformProjectorComponent, PAIToggleHoloformActionEvent>(OnHoloformToggleAction);
        SubscribeLocalEvent<PAIHoloformProjectorComponent, EntityTerminatingEvent>(OnProjectorTerminating,
            before: new[] { typeof(SharedMindSystem) });

        SubscribeLocalEvent<PAIHoloformComponent, EntityTerminatingEvent>(OnHoloformTerminating,
            before: new[] { typeof(SharedMindSystem) });
        SubscribeLocalEvent<PAIHoloformComponent, PAIToggleHoloformActionEvent>(OnHoloformToggleAction);
        SubscribeLocalEvent<PAIHoloformComponent, ComponentShutdown>(
            OnHoloformShutdownServer,
            before: new[] { typeof(SharedActionsSystem) });
        // welp i tried at least
        SubscribeLocalEvent<PAIHoloformComponent, MindRemovedMessage>(OnHoloformMindRemoved);
    }

    private void OnMapInitEvent(EntityUid uid, PAIHoloformProjectorComponent comp, MapInitEvent args)
    {
        _actions.AddAction(uid, ref comp.ToggleActionEntity, comp.ToggleAction);
    }

    private void OnHoloformToggleAction(EntityUid uid, PAIHoloformProjectorComponent comp, PAIToggleHoloformActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        ProjectHoloform(uid, comp);
    }

    private void OnHoloformToggleAction(EntityUid uid, PAIHoloformComponent comp, PAIToggleHoloformActionEvent args)
    {
        if (args.Handled || comp.Projector is not { } device)
            return;

        args.Handled = true;
        RecallHoloform(device);
    }

    public void ProjectHoloform(EntityUid deviceUid, PAIHoloformProjectorComponent? projector = null)
    {
        if (!Resolve(deviceUid, ref projector) || projector.ActiveHoloform != null)
            return;

        if (!_mind.TryGetMind(deviceUid, out var mindId, out _))
            return;

        var coords = _transform.GetMoverCoordinates(deviceUid);
        var holoform = SpawnAtPosition(projector.HoloformPrototype, coords);

        var holoComp = EnsureComp<PAIHoloformComponent>(holoform);
        holoComp.Projector = deviceUid;
        holoComp.Holochassis = projector.Holochassis;
        Dirty(holoform, holoComp);

        projector.ActiveHoloform = holoform;
        Dirty(deviceUid, projector);

        // so this should go away now that actions are copied
        // but its like. not working yet
        EntityUid? recallAction = null;
        _actions.AddAction(holoform, ref recallAction, projector.ToggleAction);

        if (!TryComp<ActionsComponent>(deviceUid, out var deviceActions))
            return;
        //_actions.GrantActions(holoform, deviceActions.Actions, deviceUid);
        //_actions.GrantContainedActions(holoform, deviceUid);
        //sob

        MoveActions(deviceUid, holoform, deviceUid);

        foreach (var actionUid in deviceActions.Actions)
        {
            if (TryComp<ActionComponent>(actionUid, out var actionComponent))
            {
                //actionComponent.ItemIconStyle = ItemActionIconStyle.NoItem;
                //Dirty(actionUid, actionComponent);
                // nvm unless i do it in yml or allow it to be changed
            }
        }

        // we use crawler/standingstate for the standing/rest visuals but don't want to actually rotate
        RemComp<RotationVisualsComponent>(holoform);

        var anchor = SpawnAtPosition("PAIHoloformAnchor", Transform(deviceUid).Coordinates);
        //_transform.SetParent(anchor, deviceUid); // done manually now... // uh this will probably change too
        projector.Anchor = anchor;

        var joint = _joints.CreateDistanceJoint(holoform, anchor, id: "pai-holoform-tether");
        joint.Damping = 0f;
        joint.Length = 5.0f;
        joint.MaxLength = 5.0f;
        joint.MinLength = 0.0f;
        joint.Stiffness = 0.0f; // these almost all get overriden anyway. cleanup later // or rework to be honest
        joint.CollideConnected = false;

        if (TryComp<JointComponent>(holoform, out var holochassisJointComp))
            Dirty(holoform, holochassisJointComp);
        if (TryComp<JointComponent>(anchor, out var anchorJointComp))
            Dirty(anchor, anchorJointComp);

        if (TryComp<PhysicsComponent>(holoform, out var physicsComp))
        {
            _physics.SetSleepingAllowed(holoform, physicsComp, false);
        }

        if (TryComp<TextToSpeechComponent>(deviceUid, out var textToSpeech) &&
            TryComp<TextToSpeechComponent>(holoform, out var holoformTextToSpeech))
        {
            holoformTextToSpeech.VoicePrototypeId = textToSpeech.VoicePrototypeId;
            Dirty(holoform, holoformTextToSpeech);
        }

        if (TryComp<LanguageSpeakerComponent>(deviceUid, out var deviceLanguage) &&
            TryComp<LanguageSpeakerComponent>(holoform, out var holochassisLanguage))
        {
            holochassisLanguage.SpokenLanguages = deviceLanguage.SpokenLanguages;
            holochassisLanguage.UnderstoodLanguages = deviceLanguage.UnderstoodLanguages;
            holochassisLanguage.CurrentLanguage = deviceLanguage.CurrentLanguage;
            Dirty(holoform, holochassisLanguage);
        }

        _metaData.SetEntityName(holoform, MetaData(deviceUid).EntityName);


        if (TryComp<ToggleableGhostRoleComponent>(deviceUid, out var toggleable))
            _togglableGhostRole.SetPauseOnMindRemoved((deviceUid, toggleable), true);
        _mind.TransferTo(mindId, holoform);

        _audio.PlayPvs(projector.ProjectHoloformSound, holoform);
    }

    protected override void RecallHoloform(EntityUid deviceUid, PAIHoloformProjectorComponent? projector = null)
    {
        if (!Resolve(deviceUid, ref projector) || projector.ActiveHoloform is not { } holoform)
            return;

        if (_mind.TryGetMind(holoform, out var mindId, out _))
            _mind.TransferTo(mindId, deviceUid);

        MoveActions(holoform, deviceUid, deviceUid);
        _joints.RemoveJoint(holoform, "pai-holoform-tether");

        if (projector.Anchor is { } anchor)
        {
            QueueDel(anchor);
            projector.Anchor = null;
        }
        _audio.PlayPvs(projector.RecallHoloformSound, Transform(holoform).Coordinates); // actually these can be in shared probably

        QueueDel(holoform);
    }
    private void OnHoloformMindRemoved(EntityUid uid, PAIHoloformComponent comp, MindRemovedMessage args)
    {
        if (comp.Projector is not { } device)
        {
            QueueDel(uid);
            return;
        }

        if (TryComp<PAIHoloformProjectorComponent>(device, out var projector))
        {
            projector.ActiveHoloform = null;
            Dirty(device, projector);
        }

        if (HasComp<ActionsComponent>(device))
        {
            MoveActions(uid, device, device);
        }

        // this is for if they ghost, hopefully
        if (args.TransferEntity != device)
        {
            RaiseLocalEvent(device, new MindRemovedMessage(args.Mind, args.Container, args.TransferEntity));
        }

        QueueDel(uid);
    }

    private void OnHoloformShutdownServer(EntityUid uid, PAIHoloformComponent comp, ComponentShutdown args)
    {
        if (comp.Projector is not { } device)
            return;

        if (TryComp<PAIHoloformProjectorComponent>(device, out var projector) && projector.ActiveHoloform == uid)
        {
            projector.ActiveHoloform = null;
            Dirty(device, projector);
        }

        if (TryComp<ToggleableGhostRoleComponent>(device, out var toggleable) &&
            !_mind.TryGetMind(device, out _, out _))
        {

            if (TryComp<MindContainerComponent>(device, out var deviceMindContainer))
            {
                _mind.TryGetMind(uid, out var mindId, out var mindComp);
                RaiseLocalEvent(device, new MindRemovedMessage((mindId, mindComp!), (device, deviceMindContainer), null));
            }
        }


        // removing the actions so that they don't get deleted, hopefully

        if (TryComp<ActionsComponent>(device, out var deviceActions))
        {
            foreach (var action in deviceActions.Actions)
            {
                if (TryComp<ActionComponent>(action, out var actionComp) && actionComp.AttachedEntity == uid)
                    _actions.RemoveAction(uid, action);
            }
        }
    }

    private void MoveActions(EntityUid from, EntityUid to, EntityUid containerOwner)
    {
        if (!TryComp<ActionsComponent>(from, out var fromActions))
            return;

        foreach (var action in fromActions.Actions.ToArray())
        {
            //_actions.RemoveAction(from, action);
            _actions.AddAction(to, action, containerOwner);
        }
    }
    private void OnProjectorTerminating(EntityUid uid, PAIHoloformProjectorComponent projector, ref EntityTerminatingEvent args)
    {
        if (projector.ActiveHoloform is not { } holoform)
            return;

        projector.ActiveHoloform = null;

        if (_mind.TryGetMind(holoform, out var mindId, out _))
            _mind.TransferTo(mindId, null);

        QueueDel(holoform);
    }

    private void OnHoloformTerminating(EntityUid uid, PAIHoloformComponent holoform, ref EntityTerminatingEvent args)
    {
        if (holoform.Projector is not { } device || TerminatingOrDeleted(device))
            return;

        if (TryComp<PAIHoloformProjectorComponent>(device, out var projector) && projector.ActiveHoloform == uid)
            projector.ActiveHoloform = null;

        if (_mind.TryGetMind(uid, out var mindId, out _))
            _mind.TransferTo(mindId, device);
    }
}
