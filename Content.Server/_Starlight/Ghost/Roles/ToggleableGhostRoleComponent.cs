// ReSharper disable once CheckNamespace
namespace Content.Server.Ghost.Roles.Components;

public sealed partial class ToggleableGhostRoleComponent
{
    /// <summary>
    /// When true, pauses the logic for OnMindRemoved to allow the mind to temporarily inhabit somewhere else
    /// </summary>
    [DataField]
    [Access(Other = AccessPermissions.ReadWrite)]
    public bool PauseOnMindRemoved;
}
