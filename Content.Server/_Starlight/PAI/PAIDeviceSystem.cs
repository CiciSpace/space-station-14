using Content.Server.Ghost.Roles;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Instruments;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind.Components;
using Content.Shared.Kitchen;
using Content.Shared.Popups;
using Content.Shared.Instruments;
using Robust.Shared.Random;
using System.Text;
using Content.Shared._Starlight.PAI;
using Content.Shared.IdentityManagement;
using Content.Shared.IdentityManagement.Components;
using Content.Shared.Mind;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player; // Starlight: PAI holochassis


namespace Content.Server._Starlight.PAI;

public sealed partial class PAIDeviceSystem : SharedPAIDeviceSystem
{
    [Dependency] private InstrumentSystem _instrumentSystem = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private ToggleableGhostRoleSystem _toggleableGhostRole = default!;
    [Dependency] private SharedAudioSystem _audio = default!; // Starlight: boot-up sound
    [Dependency] private SharedMindSystem _mind = default!;

    /// <summary>
    /// Possible symbols that can be part of a scrambled pai's name.
    /// </summary>
    private static readonly char[] SYMBOLS = new[] { '#', '~', '-', '@', '&', '^', '%', '$', '*', ' ' };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PAIComponent, UseInHandEvent>(OnUseInHand);
        // Starlight edit: Prevent order issue with the MindAddedMessage of ToggleableGhostRole.
        SubscribeLocalEvent<PAIComponent, MindAddedMessage>(
            OnMindAdded,
            before: new[] { typeof(ToggleableGhostRoleSystem) });
        SubscribeLocalEvent<PAIComponent, MindRemovedMessage>(OnMindRemoved);
        SubscribeLocalEvent<PAIComponent, BeingMicrowavedEvent>(OnMicrowaved);

        Subs.BuiEvents<PAIComponent>(PAIDeviceUiKey.Key, subs =>
        {
            subs.Event<PAIBindOwnerBuiMessage>(OnBindOwnerBuiMessage);
            subs.Event<PAIWipeDeviceBuiMessage>(OnWipeDeviceBuiMessage);
        });

        InitializePAISlotting(); // Starlight-edit: PAI's can be slotted into PDAs and computer consoles and use them.
    }

    private void OnBindOwnerBuiMessage(EntityUid uid, PAIComponent pai, PAIBindOwnerBuiMessage args) => SetBoundOwner(args.Actor, (uid, pai));

    public void SetBoundOwner(EntityUid owner, Entity<PAIComponent>pai)
    {
        if (!HasComp<IdentityComponent>(owner))
            return;

        if (pai.Comp.BoundOwner == null)
        {
            pai.Comp.BoundOwner = Identity.Entity(owner, EntityManager);
            pai.Comp.BoundOwnerName = Identity.Name(owner, EntityManager);
            Dirty<PAIComponent>((pai, pai.Comp));

            // finding the pai to raise the same event for the device menu and the configure menu
            var paiViewer = pai.Owner;
            if (TryComp<PAIHoloformProjectorComponent>(pai, out var projector) && projector.ActiveHoloform != null)
                paiViewer = projector.ActiveHoloform.Value;
            var ev = new PAIBoundOwnerUpdatedEvent(GetNetEntity(pai), GetNetEntity(owner));
            RaiseNetworkEvent(ev, owner);
            if (paiViewer != owner)
                RaiseNetworkEvent(ev, paiViewer);

            // todo soon: generic target on the pai mind. also useful for modules that come from the holochassis (hopefully like all of them)
            _popup.PopupEntity(Loc.GetString("pai-device-bound-popup", ("name", Identity.Name(owner, EntityManager))), paiViewer, paiViewer, PopupType.Large);
        }
    }

    private void OnWipeDeviceBuiMessage(EntityUid uid, PAIComponent pai, PAIWipeDeviceBuiMessage args) => Wipe((uid, pai));
    public void Wipe(Entity<PAIComponent>pai)
    {
        var paiViewer = pai.Owner;
        if (TryComp<PAIHoloformProjectorComponent>(pai, out var projector) && projector.ActiveHoloform != null)
            paiViewer = projector.ActiveHoloform.Value;

        // todo soon: generic target on the pai mind. also useful for modules that come from the holochassis (hopefully like all of them)
        _popup.PopupEntity(Loc.GetString("pai-device-wipe-popup"), paiViewer, paiViewer, PopupType.LargeCaution);

        if (_mind.TryGetMind(paiViewer, out var mindId, out _))
            _mind.TransferTo(mindId, null);
    }

    // obselete soon
    private void OnUseInHand(EntityUid uid, PAIComponent component, UseInHandEvent args)
    {
        // Not checking for Handled because ToggleableGhostRoleSystem already marks it as such.

        if (!TryComp<MindContainerComponent>(uid, out var mind) || !mind.HasMind)
            component.LastUser = args.User;
    }

    private void OnMindAdded(EntityUid uid, PAIComponent component, MindAddedMessage args)
    {
        // Starlight start: Prevent resetting the pAI if the mind comes from its holochassis.
        if (TryComp<ToggleableGhostRoleComponent>(uid, out var toggleable) && toggleable.PauseOnMindRemoved)
        {
            _toggleableGhostRole.SetPauseOnMindRemoved((uid, toggleable), false);
            return;
        }
        _audio.PlayPvs(component.PAIInstalledSound, uid);
        // Startlight end

        if (component.LastUser == null)
            return;

        // Ownership tag
        var val = Loc.GetString("pai-system-pai-name", ("owner", component.LastUser));

        // TODO Identity? People shouldn't dox-themselves by carrying around a PAI.
        // But having the pda's name permanently be "old lady's PAI" is weird.
        // Changing the PAI's identity in a way that ties it to the owner's identity also seems weird.
        // Cause then you could remotely figure out information about the owner's equipped items.

        _metaData.SetEntityName(uid, val);
    }

    private void OnMindRemoved(EntityUid uid, PAIComponent component, MindRemovedMessage args)
    {
        // Mind was removed, shutdown the PAI.

        // Starlight:  Prevent PAIs from shutting down if they are projecting a holochassis.
        if (TryComp<PAIHoloformProjectorComponent>(uid, out var projector) && projector.ActiveHoloform != null) return;

        PAITurningOff(uid);
    }

    private void OnMicrowaved(EntityUid uid, PAIComponent comp, BeingMicrowavedEvent args)
    {
        // name will always be scrambled whether it gets bricked or not, this is the reward
        ScrambleName(uid, comp);

        // randomly brick it
        if (_random.Prob(comp.BrickChance))
        {
            _popup.PopupEntity(Loc.GetString(comp.BrickPopup), uid, PopupType.LargeCaution);
            _toggleableGhostRole.Wipe(uid);
            RemComp<PAIComponent>(uid);
            RemComp<ToggleableGhostRoleComponent>(uid);
        }
        else
        {
            // you are lucky...
            _popup.PopupEntity(Loc.GetString(comp.ScramblePopup), uid, PopupType.Large);
        }
    }

    private void ScrambleName(EntityUid uid, PAIComponent comp)
    {
        // create a new random name
        var len = _random.Next(6, 18);
        var name = new StringBuilder(len);
        for (int i = 0; i < len; i++)
        {
            name.Append(_random.Pick(SYMBOLS));
        }

        // add 's pAI to the scrambled name
        var val = Loc.GetString("pai-system-pai-name-raw", ("name", name.ToString()));
        _metaData.SetEntityName(uid, val);
    }
    public void PAITurningOff(EntityUid uid)
    {
        if (TryComp<PAIComponent>(uid, out var pai))
        {
            pai.BoundOwner = null;
            pai.BoundOwnerName = null;
            Dirty<PAIComponent>((uid, pai));
        }

        //  Close the instrument interface if it was open
        //  before closing
        if (HasComp<ActiveInstrumentComponent>(uid))
        {
            _instrumentSystem.ToggleInstrumentUi(uid, uid);
        }

        //  Stop instrument
        if (TryComp<InstrumentComponent>(uid, out var instrument))
            _instrumentSystem.Clean(uid, instrument);

        if (TryComp(uid, out MetaDataComponent? metadata))
        {
            var proto = metadata.EntityPrototype;
            if (proto != null)
                _metaData.SetEntityName(uid, proto.Name);
        }
    }
}
