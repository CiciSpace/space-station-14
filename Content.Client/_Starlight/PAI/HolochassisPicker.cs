using System.Linq;
using System.Numerics;
using Content.Client._Starlight.Lobby.UI;
using Content.Shared._Starlight.PAI;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Starlight.PAI;
// this is from the voice picker, mostly.. it keeps it consistent at least?
public sealed class HolochassisPicker : BoxContainer
{
    private readonly IResourceCache _resourceCache;
    private readonly BoxContainer _list = new()
    {
        Orientation = LayoutOrientation.Vertical,
        SeparationOverride = 4,
        Margin = new Thickness(0, 0, 4, 0),
    };

    private readonly List<(PAIHolochassisPrototype Chassis, ContainerButton Card, LayeredTextureRect Preview)> _cards = new();

    private ProtoId<PAIHolochassisPrototype>? _selected;
    public event Action<PAIHolochassisPrototype>? OnChassisSelected;

    public HolochassisPicker(List<PAIHolochassisPrototype> chassisList)
    {
        _resourceCache = IoCManager.Resolve<IResourceCache>();

        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        VerticalExpand = true;
        SeparationOverride = 8;

        AddChild(new ScrollContainer
        {
            VerticalExpand = true,
            HScrollEnabled = false,
            Children = { _list },
        });

        foreach (var chassis in chassisList.OrderBy(c => Loc.GetString(c.Name)))
            AddCard(chassis);
    }

    private void AddCard(PAIHolochassisPrototype chassis)
    {
        var preview = new LayeredTextureRect
        {
            MinSize = new Vector2(48, 48),
            VerticalAlignment = VAlignment.Center,
            Stretch = TextureRect.StretchMode.KeepAspectCentered,
        };

        UpdatePreviewLayers(preview, chassis);

        var card = new ContainerButton
        {
            HorizontalExpand = true,
            StyleClasses = { MarkingCard.StyleClassCard },
            Children =
            {
                new BoxContainer
                {
                    Orientation = LayoutOrientation.Horizontal,
                    Margin = new Thickness(8, 4),
                    SeparationOverride = 10,
                    Children =
                    {
                        preview,
                        new Label
                        {
                            Text = Loc.GetString(chassis.Name),
                            StyleClasses = { "TraitsEntryNameLabel" },
                            HorizontalExpand = true,
                        },
                    },
                },
            },
        };

        card.OnPressed += _ =>
        {
            if (_selected == chassis.ID)
                return;
            Select(chassis.ID);
            OnChassisSelected?.Invoke(chassis);
        };

        _cards.Add((chassis, card, preview));
        _list.AddChild(card);
    }

    private void UpdatePreviewLayers(LayeredTextureRect preview, PAIHolochassisPrototype chassis)
    {
        var rsiPath = new ResPath("/Textures") / chassis.Sprite;
        if (!_resourceCache.TryGetResource<RSIResource>(rsiPath, out var rsiRes))
            return;

        var textures = new List<Texture>();

        if (rsiRes.RSI.TryGetState("holochassis", out var baseState))
            textures.Add(baseState.Frame0);

        if (rsiRes.RSI.TryGetState("holochassis-glow", out var glowState))
            textures.Add(glowState.Frame0);

        preview.Textures = textures; // so uh. not sure if i can set the glow color
    }

    public void Select(ProtoId<PAIHolochassisPrototype>? chassisId)
    {
        _selected = chassisId;
        foreach (var (chassis, card, _) in _cards)
        {
            if (chassis.ID == chassisId)
                card.AddStyleClass(MarkingCard.StyleClassPicked);
            else
                card.RemoveStyleClass(MarkingCard.StyleClassPicked);
        }
    }
}
