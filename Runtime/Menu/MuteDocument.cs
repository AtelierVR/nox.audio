using System;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;

namespace Nox.Audio.Runtime {
	/// <summary>
	/// Microphone button of the menu: it renders from the state of the audio client (mute, speak mode), so
	/// the icon follows the current state at each menu render.
	/// </summary>
	internal sealed class MuteDocument : UiPartDocument {
		private readonly Func<string> _icon;
		private readonly Action _press;

		internal MuteDocument(IContext context, Func<string> icon, Action press) : base(context) {
			_icon  = icon;
			_press = press;
		}

		public override string Path
			=> "audio.mute";

		public override UiNode Render(IContext context)
			=> UiLayout.SpecialAction(_icon(), _press);
	}
}
