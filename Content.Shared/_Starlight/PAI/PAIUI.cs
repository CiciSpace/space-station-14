using Robust.Shared.Serialization;

namespace Content.Shared._Starlight.PAI;

[Serializable, NetSerializable]
public enum PAIConfigureUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum PAIDeviceUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class PAIBindOwnerBuiMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class PAIWipeDeviceBuiMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class PAIRenameBuiMessage(string name) : BoundUserInterfaceMessage
{
    public string Name = name;
}
[Serializable, NetSerializable]
public sealed class PAISelectVoiceBuiMessage(string voiceId) : BoundUserInterfaceMessage
{
    public string VoiceId = voiceId;
}

[Serializable, NetSerializable]
public sealed class PAISelectHolochassisBuiMessage(string holochassisId) : BoundUserInterfaceMessage
{
    public string HolochassisId = holochassisId;
}

[Serializable, NetSerializable]
public sealed class PAISelectColorBuiMessage(Color color) : BoundUserInterfaceMessage
{
    public Color Color = color;
}
