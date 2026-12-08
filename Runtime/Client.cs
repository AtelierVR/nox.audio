using System;
using Nox.Audio.Players;
using Nox.CCK.Audio;
using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Events;
using Nox.CCK.Mods.Initializers;
using Nox.CCK.Utils;
using Nox.UI;
using Nox.UI.Declarative;

namespace Nox.Audio.Runtime {
	public class Client : IClientModInitializer {
		private const string MUTE_EVENT = "mute";

		private IClientModCoreAPI _core;
		private EventSubscription[] _events = Array.Empty<EventSubscription>();
		private uint[] _documents = Array.Empty<uint>();

		private SpeakMode _mode = SpeakMode.Normal;
		private bool _muted;

		private IUiAPI Ui
			=> _core?.ModAPI?.GetMod("ui")?.GetInstance<IUiAPI>();

		private PartGenerator _generator;

		private IMicrophoneAPI Microphones
			=> _core?.ModAPI?.GetMod("audio")?.GetInstance<IMicrophoneAPI>();

		public void OnInitializeClient(IClientModCoreAPI api) {
			_core = api;

			_events = new[] {
				api.EventAPI.Subscribe("voice.status_changed", OnVoiceStatus),
				api.EventAPI.Subscribe("voice.speak_mode_changed", OnSpeakModeChanged),
				api.EventAPI.Subscribe("audio.microphone.current_changed", OnMicrophoneChanged),
				api.EventAPI.Subscribe("audio.microphone.mute_changed", OnMicrophoneChanged),
				api.EventAPI.Subscribe("audio.microphone.volume_changed", OnMicrophoneChanged),
			};

			RefreshMuted();

			if (Ui != null) {
				_generator = new PartGenerator(
					Consume,
					compatible: part => part.Key == MenuPart.Actions
				);

				_documents = new[] {
					Ui.Documents.Register(_generator)
				};
			}
		}

		public void OnDisposeClient() {
			foreach (var document in _documents)
				Ui?.Documents?.Unregister(document);

			_documents = Array.Empty<uint>();

			_generator = null;

			if (_core != null)
				foreach (var subscription in _events)
					_core.EventAPI.Unsubscribe(subscription);

			_events = Array.Empty<EventSubscription>();
			_core = null;
		}

		/// <summary>
		/// The part is built again from the generator: the document renders the icon of the current state, so the menu
		/// asks for it anew instead of reusing the tree of the previous one.
		/// </summary>
		private void Publish()
			=> _generator?.Changed.Invoke();

		private IDocument Consume(IContext context)
			=> context == null
				? null
				: new MuteDocument(context, () => Icon, ToggleMute).Build();

		private void ToggleMute()
			=> _core?.EventAPI.Emit(MUTE_EVENT);

		private string Icon
			=> "icons/audio/" + IconOf(_mode, _muted || _mode == SpeakMode.Muted) + ".png";

		private void OnVoiceStatus(EventData context) {
			if (context.TryGet(1, out bool muted))
				_muted = muted;

			if (context.TryGet(3, out int speak) && speak != (int)SpeakMode.Muted)
				_mode = (SpeakMode)speak;

			Publish();
		}

		private void OnSpeakModeChanged(EventData context) {
			if (!context.TryGet(1, out SpeakMode mode) && !context.TryGet(0, out mode))
				return;

			_mode = mode;
			Publish();
		}

		private void OnMicrophoneChanged(EventData context) {
			RefreshMuted();
			Publish();
		}

		private void RefreshMuted() {
			var microphone = Microphones?.Current ?? Microphones?.Default;
			if (microphone != null)
				_muted = microphone.IsSilent();
		}

		private static string IconOf(SpeakMode mode, bool muted)
			=> muted
				? "mute"
				: mode is >= SpeakMode.Whisper and <= SpeakMode.Broadcast && mode != SpeakMode.Normal
					? mode.ToString().ToSnakeCase()
					: "normal";
	}
}
