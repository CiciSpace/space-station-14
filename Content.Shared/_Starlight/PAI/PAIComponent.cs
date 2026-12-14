using Content.Shared.Actions;
using Robust.Shared.Audio;

// ReSharper disable once CheckNamespace
namespace Content.Shared.PAI;

public sealed partial class PAIComponent : Component
{
    [DataField("PAIColor")]
    [AutoNetworkedField]
    public Color PAIColor = Color.LimeGreen;

    [DataField("PAIInstalledSound")]
    public SoundSpecifier PAIInstalledSound =  new SoundPathSpecifier("/Audio/_Starlight/Effects/PAI/pai_boot.ogg");
}

[ByRefEvent]
public record struct PAIColorChangedEvent(Color color)
{
    public Color Color = color;
}
public sealed partial class PAIPDAActionEvent : InstantActionEvent
{
}

public sealed partial class PAIConsoleActionEvent : InstantActionEvent
{
}
