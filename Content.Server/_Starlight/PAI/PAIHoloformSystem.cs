using System.Linq;
using Content.Server.Actions;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Mind;
using Content.Shared._Starlight.PAI;
using Content.Shared._Starlight.TextToSpeech;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Mind.Components;
using Content.Shared.PAI;
using Content.Shared.Rotation;

namespace Content.Server._Starlight.PAI;

public sealed class PAIHoloformSystem : EntitySystem
{
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();


        SubscribeLocalEvent<PAIHoloformProjectorComponent, MapInitEvent>(OnMapInitEvent);
        SubscribeLocalEvent<PAIHoloformProjectorComponent, PAIToggleHoloformActionEvent>(OnHoloformToggleAction);
        SubscribeLocalEvent<PAIHoloformProjectorComponent, EntityTerminatingEvent>(OnEntityTerminingEvent);

        SubscribeLocalEvent<PAIHoloformComponent, PAIToggleHoloformActionEvent>(OnHoloformToggleAction);
        SubscribeLocalEvent<PAIHoloformComponent, ComponentShutdown>(
            OnHoloformShutdown,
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
        var holoform = Spawn(projector.HoloformPrototype, coords);

        var holoComp = EnsureComp<PAIHoloformComponent>(holoform);
        holoComp.Projector = deviceUid;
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

        _metaData.SetEntityName(holoform, MetaData(deviceUid).EntityName);

        if (TryComp<TextToSpeechComponent>(deviceUid, out var textToSpeech) &&
            TryComp<TextToSpeechComponent>(holoform, out var holoformTextToSpeech))
        {
            holoformTextToSpeech.VoicePrototypeId = textToSpeech.VoicePrototypeId;
            Dirty(holoform, holoformTextToSpeech);
        }

        if (TryComp<ToggleableGhostRoleComponent>(deviceUid, out var toggleable))
            toggleable.PauseOnMindRemoved = true;
        _mind.TransferTo(mindId, holoform);
    }

    public void RecallHoloform(EntityUid deviceUid, PAIHoloformProjectorComponent? projector = null)
    {
        if (!Resolve(deviceUid, ref projector) || projector.ActiveHoloform is not { } holoform)
            return;

        if (_mind.TryGetMind(holoform, out var mindId, out _))
            _mind.TransferTo(mindId, deviceUid);

        MoveActions(holoform, deviceUid, deviceUid);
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

        if (TryComp<ToggleableGhostRoleComponent>(device, out var toggleable))
        {
            toggleable.PauseOnMindRemoved = false;
        }

        // this is for if they ghost, hopefully
        if (args.TransferEntity != device)
        {
            RaiseLocalEvent(device, new MindRemovedMessage(args.Mind, args.Container, args.TransferEntity));
        }

        QueueDel(uid);
    }

    private void OnHoloformShutdown(EntityUid uid, PAIHoloformComponent comp, ComponentShutdown args)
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
            toggleable.PauseOnMindRemoved = false;
        }


        // removing the actions so that they don't get deleted, hopefully

        if (TryComp<ActionsComponent>(device, out var deviceActions))
        {
            foreach (var action in deviceActions.Actions)
                _actions.RemoveAction(uid, action);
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



    private void OnEntityTerminingEvent(EntityUid uid, PAIHoloformProjectorComponent comp, ref EntityTerminatingEvent args)
    {
        if (comp.ActiveHoloform is not { } holoform)
            return;

        comp.ActiveHoloform = null;

        if (_mind.TryGetMind(holoform, out var mindId, out _))
            _mind.TransferTo(mindId, null);

        QueueDel(holoform);
    }
}
