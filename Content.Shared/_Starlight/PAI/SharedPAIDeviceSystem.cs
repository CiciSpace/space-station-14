using Robust.Shared.Serialization;

namespace Content.Shared._Starlight.PAI;

public abstract partial class SharedPAIDeviceSystem : EntitySystem
{
    [Serializable, NetSerializable]
    public sealed class PAIBoundOwnerUpdatedEvent(NetEntity device, NetEntity owner) : EntityEventArgs
    {
        public readonly NetEntity Device = device;
        public readonly NetEntity Owner = owner;
    }

    [Serializable, NetSerializable]
    public sealed class PAINameUpdatedEvent(NetEntity device, string name) : EntityEventArgs
    {
        public readonly NetEntity Device = device;
        public readonly string Name = name;
    }
}
