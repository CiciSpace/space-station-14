using Robust.Shared.GameStates;
using Content.Shared.Actions;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.Audio;

namespace Content.Shared._Starlight.PAI;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(true)]
public sealed partial class PAIComponent : Component
{
    [DataField("PAIColor")]
    [AutoNetworkedField]
    public Color PAIColor = Color.LimeGreen;

    [DataField("PAIInstalledSound")]
    public SoundSpecifier PAIInstalledSound =  new SoundPathSpecifier("/Audio/_Starlight/Effects/PAI/pai_boot.ogg");

    /// <summary>
    /// The last person who activated this PAI.
    /// Used for assigning the name.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public EntityUid? LastUser;


    [DataField, ViewVariables(VVAccess.ReadWrite)]
    [AutoNetworkedField]
    public EntityUid? BoundOwner;

    // maybe required in addition
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    [AutoNetworkedField]
    public string? BoundOwnerName;

    /// <summary>
    /// When microwaved there is this chance to brick the pai, kicking out its player and preventing it from being used again.
    /// </summary>
    [DataField]
    public float BrickChance = 0.5f;

    /// <summary>
    /// Locale id for the popup shown when the pai gets bricked.
    /// </summary>
    [DataField]
    public string BrickPopup = "pai-system-brick-popup";

    /// <summary>
    /// Locale id for the popup shown when the pai is microwaved but does not get bricked.
    /// </summary>
    [DataField]
    public string ScramblePopup = "pai-system-scramble-popup";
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
