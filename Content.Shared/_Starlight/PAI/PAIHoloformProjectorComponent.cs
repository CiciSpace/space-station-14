using Content.Shared.Actions;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Starlight.PAI;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class PAIHoloformProjectorComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<PAIHolochassisPrototype> Holochassis = "PAIHolochassisCat";

    [DataField]
    public EntProtoId HoloformPrototype = "MobPAIHoloform";

    [DataField, AutoNetworkedField]
    public EntityUid? ActiveHoloform;

    [DataField]
    public EntProtoId ToggleAction = "ActionPAIToggleHoloform";

    [DataField, AutoNetworkedField]
    public EntityUid? ToggleActionEntity;

    [DataField, AutoNetworkedField]
    public float TetherRangeFree = 4.0f;

    [DataField, AutoNetworkedField]
    public float TetherRangeRetract = 6f;

    [DataField, AutoNetworkedField]
    public float TetherPullStrength = 350.0f; // i'll probably hardcode a good value later

    [DataField, AutoNetworkedField]
    public EntityUid? Anchor;

    [DataField, AutoNetworkedField]
    public SoundSpecifier? ProjectHoloformSound = new SoundPathSpecifier("/Audio/_Starlight/CosmicCult/cosmic_unwield.ogg",
        AudioParams.Default.WithVolume(1f).WithPitchScale(1.2f).WithVariation(0.1f)); // placeholder coscult sounds

    [DataField, AutoNetworkedField]
    public SoundSpecifier? RecallHoloformSound = new SoundPathSpecifier("/Audio/_Starlight/CosmicCult/cosmic_unwield.ogg",
        AudioParams.Default.WithVolume(2f).WithPitchScale(1.5f).WithVariation(0.1f));


}

public sealed partial class PAIToggleHoloformActionEvent : InstantActionEvent;
