// ReSharper disable once CheckNamespace

using Content.Shared.Mind;

namespace Content.Server.Ghost.Roles;

using Content.Server.Ghost.Roles.Components;
public sealed partial class ToggleableGhostRoleSystem
{
    public void SetPauseOnMindRemoved(Entity<ToggleableGhostRoleComponent?> ent, bool paused)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        ent.Comp.PauseOnMindRemoved = paused;
        UpdateAppearance(ent, ToggleableGhostRoleStatus.Paused);
    }
}
