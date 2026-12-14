using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype.Array;
using Robust.Shared.Utility;

namespace Content.Shared._Starlight.PAI;

[Prototype("paiHolochassis")]
public sealed partial class PAIHolochassisPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name { get; private set; }

    [DataField(required: true)]
    public ResPath Sprite { get; private set; }

    [DataField(required: false)]
    public Boolean HasWalk { get; private set; }


}
