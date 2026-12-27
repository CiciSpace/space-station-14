using Content.Server._Starlight.TextToSpeech;
using Content.Server.Administration.Logs;
using Content.Shared._Starlight.PAI;
using Content.Shared._Starlight.TextToSpeech;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Starlight.PAI;

public sealed partial class PAIConfigureSystem : SharedPAIConfigureSystem
{
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private IPrototypeManager _protoManager = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IConfigurationManager _cfgManager = default!;
    [Dependency] private TTSSystem _tts = default!;

    private int _maxNameLength;
    public override void Initialize()
    {
        base.Initialize();


        Subs.BuiEvents<PAIComponent>(PAIConfigureUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnConfigureUIOpened);
            subs.Event<PAIRenameBuiMessage>(OnSetNameBuiMessage);
            subs.Event<PAISelectVoiceBuiMessage>(OnSetVoiceBuiMessage);
        });

        /*
        Subs.BuiEvents<PAIComponent>(PAIDeviceUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnDeviceUIOpened);
        });
        */

        Subs.CVar(_cfgManager, CCVars.MaxNameLength, value => _maxNameLength = value, true);

    }

    private void OnConfigureUIOpened(EntityUid uid, PAIComponent component, BoundUIOpenedEvent args)
    {
    }

    private void OnDeviceUIOpened(EntityUid uid, PAIComponent component, BoundUIOpenedEvent args)
    {
    }

    private void OnSetNameBuiMessage(Entity<PAIComponent> ent, ref PAIRenameBuiMessage args)
    {
        if (args.Name.Length > _maxNameLength ||
            args.Name.Length == 0 ||
            string.IsNullOrWhiteSpace(args.Name) ||
            string.IsNullOrEmpty(args.Name))
            return;

        var name = args.Name.Trim();

        var metaData = MetaData(ent);

        if (metaData.EntityName.Equals(name, StringComparison.InvariantCulture))
            return;

        _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(args.Actor):player} set their own pAI name to: {name}");
        _metaData.SetEntityName(ent, name, metaData, true);
        if (HoloformFromPAI(ent) is { } holoform)
        {
            _metaData.SetEntityName(holoform, name, raiseEvents: true);
        }

        RaiseNetworkEvent(new SharedPAIDeviceSystem.PAINameUpdatedEvent(GetNetEntity(ent), name), Filter.Pvs(ent));

    }
    private void OnSetVoiceBuiMessage(Entity<PAIComponent> ent, ref PAISelectVoiceBuiMessage args)
    {
        if (TryComp<TextToSpeechComponent>(ent, out var textToSpeechComponent))
        {
            _protoManager.TryIndex(args.VoiceId, out VoicePrototype? voice);
            if (voice != null)
            {
                textToSpeechComponent.VoicePrototypeId = voice;
                Dirty(ent, textToSpeechComponent);
            }
        }

        if (HoloformFromPAI(ent) is { } holoform)
        {
            if (TryComp<TextToSpeechComponent>(ent, out var textToSpeech) &&
                TryComp<TextToSpeechComponent>(holoform, out var holoformTextToSpeech))
            {
                holoformTextToSpeech.VoicePrototypeId = textToSpeech.VoicePrototypeId;
                Dirty(holoform, holoformTextToSpeech);
            }
        }
    }
}
