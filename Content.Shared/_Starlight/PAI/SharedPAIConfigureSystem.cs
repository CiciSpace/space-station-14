using Content.Shared.Mind.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;

namespace Content.Shared._Starlight.PAI;
using Content.Shared.Toggleable;
using Content.Shared.Light;
using Content.Shared.PAI;


public abstract partial class SharedPAIConfigureSystem : EntitySystem
{
    [Dependency] private SharedPointLightSystem _pointLight = default!;
    [Dependency] private IPrototypeManager _protoManager = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    public override void Initialize()
    {
        base.Initialize();
        Subs.BuiEvents<PAIComponent>(PAIConfigureUiKey.Key, subs =>
        {
            subs.Event<PAISelectColorBuiMessage>(OnPAIColorChanged);
            subs.Event<PAISelectHolochassisBuiMessage>(OnPAIHolochassisChanged);
        });

        SubscribeLocalEvent<PAIComponent, BoundUserInterfaceCheckRangeEvent>(OnBoundUserInterfaceCheckRangeEvent);
    }

    // i forgot i made this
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

        if (TryComp<PAIHoloformProjectorComponent>(ent, out var projector) &&
            projector.ActiveHoloform is { } holoform)
        {
            _pointLight.SetColor(holoform, args.Color);
        }

        var ev = new PAIColorChangedEvent(args.Color);
        RaiseLocalEvent(ent, ref ev);
    }

    private void OnPAIHolochassisChanged(Entity<PAIComponent> ent, ref PAISelectHolochassisBuiMessage args)
    {
        if (!TryComp<PAIHoloformProjectorComponent>(ent, out var projector))
            return;

        _protoManager.TryIndex(args.HolochassisId, out PAIHolochassisPrototype? holochassisPrototype);
        if (holochassisPrototype is not null)
        {

            projector.Holochassis = holochassisPrototype;
            Dirty(ent, projector);

            if (projector.ActiveHoloform is { } holoform &&
                TryComp<PAIHoloformComponent>(holoform, out var holoformComp))
            {
                holoformComp.Holochassis = holochassisPrototype;
                Dirty(holoform, holoformComp);
                _audio.PlayPvs(projector.ProjectHoloformSound, holoform);
            }
        }
    }
}
