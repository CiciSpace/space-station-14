using Content.Shared._Starlight.PAI;
using Content.Shared.PAI;
using Content.Shared.Toggleable;
using Robust.Client.GameObjects;

namespace Content.Client._Starlight.PAI;

public sealed partial class PAIConfigureSystem : SharedPAIConfigureSystem
{
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private SharedPointLightSystem _pointLight = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PAIComponent, ComponentStartup>(OnComponentStartup);
        SubscribeLocalEvent<PAIComponent, AfterAutoHandleStateEvent>(OnAfterAutoState);
        SubscribeLocalEvent<PAIComponent, PAIColorChangedEvent>(OnColorChangedEvent);
    }

    private void OnAfterAutoState(Entity<PAIComponent> ent, ref AfterAutoHandleStateEvent args) =>
        RefreshScreenColor(ent);

    private void OnComponentStartup(EntityUid uid, PAIComponent paiComponent, ComponentStartup args) =>
        RefreshScreenColor((uid, paiComponent));

    private void OnColorChangedEvent(Entity<PAIComponent> ent, ref PAIColorChangedEvent args) =>
        RefreshScreenColor(ent);

    public void RefreshScreenColor(Entity<PAIComponent> ent)
    {
        if (TryComp<PAIHoloformProjectorComponent>(ent, out var holoformProjector))
        {
            if (holoformProjector.ActiveHoloform is { } holoform)
            {
                if (TryComp<PAIHoloformComponent>(holoform, out var holoformComponent))
                {
                    RefreshHoloformColor((holoform, holoformComponent));
                }
            }
        }

        if (TryComp<SpriteComponent>(ent, out var sprite))
        {
            if (_sprite.LayerMapTryGet((ent, sprite), "screen", out var layer, false))
            {
                _sprite.LayerSetColor((ent, sprite), layer, ent.Comp.PAIColor);
            }
        }
    }

    public void RefreshHoloformColor(Entity<PAIHoloformComponent> ent)
    {
        // it probably shouldn't work like this and instead should be set by the configure event?

        var color = Color.LimeGreen;
        if (ent.Comp.Projector is { } device && TryComp<PAIComponent>(device, out var paiComp))
            color = paiComp.PAIColor;

        // so. maybe instead of manually remaking a visualizer for no reason, instead just...
        if (TryComp<AppearanceComponent>(ent, out var appearance))
        {
            //_appearance.SetData(ent, ToggleableVisuals.Enabled, true, appearance);
            _appearance.SetData(ent, ToggleableVisuals.Color, color, appearance);
        }

        if (TryComp<PointLightComponent>(ent, out var light))
        {
            _pointLight.SetColor(ent, color, light);
        }

    }
}
