using Content.Shared._Starlight.PAI;
using Robust.Client.UserInterface;

namespace Content.Client._Starlight.PAI;

public sealed class PAIConfigureBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private PAIConfigureWindow? _window;

    public PAIConfigureBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<PAIConfigureWindow>();
        _window.Open();

        _window.SetEntity(Owner);

        _window.RenameButtonPressed += name =>
        {
            SendMessage(new PAIRenameBuiMessage(name));
        };

        _window.SelectedVoice += voice =>
        {
            SendMessage(new PAISelectVoiceBuiMessage(voice.ID));
        };

        _window.SelectedHolochassis += holochassis =>
        {
            SendMessage(new PAISelectHolochassisBuiMessage(holochassis.ID));
        };

        _window.SelectedColor += color =>
        {
            SendPredictedMessage(new PAISelectColorBuiMessage(color));
        };
    }

    public void OnBoundOwnerUpdated(EntityUid owner)
    {
        _window?.OnBoundOwnerUpdated(owner);
    }

    protected override void Dispose(bool disposing)
    {
        if (_window != null)
        {
            if (_window.VoicePopup != null) _window.VoicePopup.Close();
            if (_window.HolochassisPopup != null) _window.HolochassisPopup.Close();
        }
        if (disposing == false) return;
        base.Dispose(disposing);
    }
}
