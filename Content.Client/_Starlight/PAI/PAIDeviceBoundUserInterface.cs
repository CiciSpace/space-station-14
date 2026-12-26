using Content.Shared._Starlight.PAI;
using Robust.Client.UserInterface;

namespace Content.Client._Starlight.PAI;

public sealed class PAIDeviceBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private PAIDeviceWindow? _window;

    public PAIDeviceBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<PAIDeviceWindow>();
        _window.Open();

        //_window.SetEntity(Owner);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing == false) return;
        base.Dispose(disposing);
    }
}
