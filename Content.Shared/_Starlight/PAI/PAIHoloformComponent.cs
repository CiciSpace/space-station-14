using Content.Shared.Actions;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Starlight.PAI;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(true)]
public sealed partial class PAIHoloformComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<PAIHolochassisPrototype> Holochassis = "PAIHolochassisCat";

    [DataField, AutoNetworkedField]
    public EntityUid? Projector;
}
