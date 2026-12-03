using Content.Shared.Toggleable;

namespace Content.Shared._Starlight.PAI;
using Content.Shared.PAI;


public abstract partial class SharedPAIConfigureSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        Subs.BuiEvents<PAIComponent>(PAIConfigureUiKey.Key, subs =>
        {
            subs.Event<PAISelectColorBuiMessage>(OnPAIColorChanged);
        });

        SubscribeLocalEvent<PAIComponent, BoundUserInterfaceCheckRangeEvent>(OnBoundUserInterfaceCheckRangeEvent);
    }

    public Entity<PAIHoloformComponent>? HoloformFromPAI(Entity<PAIComponent> ent)
    {
        if (!TryComp<PAIHoloformProjectorComponent>(ent, out var projector) ||
            projector.ActiveHoloform is not { } holoform ||
            !TryComp<PAIHoloformComponent>(holoform, out var holoComp))
        {
            return null;
        }

        return (holoform, holoComp);
    }


    private void OnBoundUserInterfaceCheckRangeEvent(EntityUid uid, PAIComponent component, ref BoundUserInterfaceCheckRangeEvent args)
    {
        // this needs an actual check that it is the right holoform but i can do that when it is linked
        if (TryComp<PAIHoloformComponent>(args.Actor, out var holo))
        {
            args.Result = BoundUserInterfaceRangeResult.Pass;
        }
    }

    private void OnPAIColorChanged(Entity<PAIComponent> ent, ref PAISelectColorBuiMessage args)
    {
        if (ent.Comp.PAIColor == args.Color) return;

        ent.Comp.PAIColor = args.Color;
        Dirty(ent, ent.Comp);

        var ev = new PAIColorChangedEvent(args.Color);
        RaiseLocalEvent(ent, ref ev);
    }
}
