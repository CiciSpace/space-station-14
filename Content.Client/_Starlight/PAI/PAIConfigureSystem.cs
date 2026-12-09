using Content.Shared._Starlight.PAI;
using Content.Shared.PAI;
using Robust.Client.GameObjects;

namespace Content.Client._Starlight.PAI;

public sealed class PAIConfigureSystem : SharedPAIConfigureSystem
{
    [Dependency] private readonly SpriteSystem _sprite = default!;
    [Dependency] private readonly SharedPointLightSystem _pointLight = default!;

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
        if (ent.Comp.Projector is not { } projector ||
            !TryComp<PAIComponent>(projector, out var pai))
        {
            return;
        }

        if (TryComp<SpriteComponent>(ent, out var holoformSprite) &&
            _sprite.LayerMapTryGet((ent, holoformSprite), "glow", out var layerGlow, false))
        {
            _sprite.LayerSetColor((ent, holoformSprite), layerGlow, pai.PAIColor);
        }

        if (TryComp<PointLightComponent>(ent, out var light))
        {
            _pointLight.SetColor(ent, pai.PAIColor, light);
        }
    }
}
