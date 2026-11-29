using Content.Shared.Actions;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Starlight.PAI;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class PAIHoloformProjectorComponent : Component
{
    [DataField]
    public EntProtoId HoloformPrototype = "MobPAIHoloform";

    [DataField, AutoNetworkedField]
    public EntityUid? ActiveHoloform;

    [DataField]
    public EntProtoId ToggleAction = "ActionPAIToggleHoloform";

    [DataField, AutoNetworkedField]
    public EntityUid? ToggleActionEntity;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class PAIHoloformComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? Projector;
}

public sealed partial class PAIToggleHoloformActionEvent : InstantActionEvent;
