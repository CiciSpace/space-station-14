using Content.Shared._Starlight.PAI;

namespace Content.Client._Starlight.PAI;

public sealed class PAIDeviceSystem : SharedPAIDeviceSystem
{
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;
    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<PAIBoundOwnerUpdatedEvent>(OnBoundOwnerUpdated);
        SubscribeNetworkEvent<PAINameUpdatedEvent>(OnPAINameUpdated);
    }

    private void OnPAINameUpdated(PAINameUpdatedEvent args)
    {
        if (_ui.TryGetOpenUi<PAIDeviceBoundUserInterface>(GetEntity(args.Device), PAIDeviceUiKey.Key, out var deviceBui))
            deviceBui.OnPAINameUpdated(args.Name);
    }

    private void OnBoundOwnerUpdated(PAIBoundOwnerUpdatedEvent args)
    {
        if (_ui.TryGetOpenUi<PAIDeviceBoundUserInterface>(GetEntity(args.Device), PAIDeviceUiKey.Key, out var deviceBui))
            deviceBui.OnBoundOwnerUpdated(GetEntity(args.Owner));

        if (_ui.TryGetOpenUi<PAIConfigureBoundUserInterface>(GetEntity(args.Device), PAIConfigureUiKey.Key, out var configureBui))
            configureBui.OnBoundOwnerUpdated(GetEntity(args.Owner));
    }
}
