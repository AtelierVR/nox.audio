using System;
using Nox.CCK.Audio;
using Nox.CCK.Mods.Events;
using Nox.CCK.Settings;
using Nox.CCK.Utils;
using Nox.Settings;
using Nox.UI;
using UnityEngine;

namespace Nox.Audio.Runtime.Channels {
	/// <summary>
	/// Combined volume slider + mute toggle for a <see cref="ChannelAudio"/> channel.
	/// Generated automatically by <see cref="ChannelManager"/> on Register.
	/// Uses the volume.prefab which contains both a range slider and a toggle.
	/// </summary>
	public sealed class ChannelSetting : RangeHandler, IAudioSetting {
		private readonly ChannelAudio _channel;
		private ToggleField _field;
		private EventSubscription[] _events = Array.Empty<EventSubscription>();

		public override string[] Path
			=> new[] { "audio", "channel", _channel.Id };

		public override int Order
			=> _channel.Priority;

		protected override bool HasToggle
			=> true;

		protected override bool ToggleValue
			=> _channel.IsMuted;

		protected override void OnToggleValueChanged(bool value) {
			_channel.IsMuted = value;
			UpdateMuteType();
		}

		override protected GameObject GetPrefab()
			=> Main.CoreAPI.AssetAPI.GetAsset<GameObject>("settings:prefabs/volume.prefab");

		public ChannelSetting(ChannelAudio channel) {
			_channel = channel;
			SetRange(0f, 1f);
			SetStep(0.01f);
			SetLabelKey($"settings.entry.audio.channel.{channel.Id}");
			SetValueKey("settings.range.value.percent");
			SetValue(channel.Volume, notify: false);
		}

		public override GameObject GetContent(RectTransform transform, IMenu menu) {
			var go = base.GetContent(transform, menu);

			_field = go.GetOrAddComponent<ToggleField>();
			_field.prefab = Main.CoreAPI.AssetAPI.GetAsset<GameObject>("settings:prefabs/toggle.prefab");
			_field.keepLabel = false;
			_field.Build();
			_field.OnValueChanged.AddListener(OnToggleChanged);

			// A parent may be muted/unmuted: our effective state follows it, so the row must too.
			_events = new[] {
				Main.CoreAPI.EventAPI.Subscribe("audio.channel.mute_changed", OnChannelMuteChanged)
			};

			Refresh();

			return go;
		}

		private void OnToggleChanged(bool value) {
			_channel.IsMuted = value;
			UpdateMuteType();
		}

		/// <summary>
		/// Any channel may be one of our parents: recompute the row instead of tracking the chain here
		/// (<see cref="ChannelAudio.IsEffectivelyMuted"/> already walks it).
		/// </summary>
		private void OnChannelMuteChanged(EventData context) {
			if (!context.TryGet<IChannelAudio>(0, out var channel) || channel == null)
				return;

			Refresh();
		}

		/// <summary>Re-reads the channel states into the row (silent: the toggle is not a user input).</summary>
		private void Refresh() {
			_field?.SetValue(_channel.IsMuted);

			UpdateMuteType();
		}

		public override void OnUpdated(IHandler handler)
			=> UpdateMuteType();

		private void UpdateMuteType()
			=> SetTypeKey(
				_channel.IsSilent()
					? "mute.active"
					: "settings.range.type.empty"
			);

		override protected void OnValueChanged(float value)
			=> _channel.Volume = value;

		override protected void OnDestroy() {
			base.OnDestroy();

			foreach (var subscription in _events)
				Main.CoreAPI?.EventAPI.Unsubscribe(subscription);
			_events = Array.Empty<EventSubscription>();

			if (_field)
				_field.OnValueChanged.RemoveListener(OnToggleChanged);

			_field = null;
		}

		public void Dispose() { }
	}
}
