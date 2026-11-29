// ReSharper disable once CheckNamespace
namespace Content.Server.Ghost.Roles;

using Content.Server.Ghost.Roles.Components;
public sealed partial class ToggleableGhostRoleSystem
{
    public void SetPauseOnMindRemoved(EntityUid uid, bool paused, ToggleableGhostRoleComponent? component = null)
    {
        if (!Resolve(uid, ref component, logMissing: false))
            return;

        component.PauseOnMindRemoved = paused;
    }
}
