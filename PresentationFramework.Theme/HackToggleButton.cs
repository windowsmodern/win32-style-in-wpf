using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace System.Windows.Controls
{
	/// <summary>
	/// <see cref="HackButton"/> 的切换按钮版本：勾选状态沿用 <see cref="ToggleButton"/> 的 IsChecked，
	/// 只有背景改成五张九宫格图。勾选后（且未悬停/按下/禁用）用 <see cref="ActiveSource"/> 作为静止态，
	/// 未勾选用 <see cref="NormalSource"/>。不依赖主题字典。
	/// </summary>
	public class HackToggleButton: ToggleButton, IHackButtonStateTarget
	{
		private readonly HackButtonChrome _chrome;
		private ButtonBase _contentStateSource;
		private UIElement _ownerStateSource;
		private bool _templateActive;
		private EventHandler _contentStateHandler;
		static HackToggleButton ()
		{
			DefaultStyleKeyProperty.OverrideMetadata (typeof (HackToggleButton), new FrameworkPropertyMetadata (typeof (HackToggleButton)));
			// TrackOwnerState 打开时强制不参与命中，事件交给 TemplatedParent / Parent
			IsHitTestVisibleProperty.OverrideMetadata (typeof (HackToggleButton), new FrameworkPropertyMetadata (true, null, CoerceIsHitTestVisible));
		}
		public HackToggleButton ()
		{
			// 不要在这里给 Style 赋值：局部 Style 会压过隐式样式，也会压过 ControlTemplate 里
			// 设置的 Style（*Source 属性就因此无法由 Style 提供）。
			// 基础按钮的主题样式由 DefaultStyleKey 覆盖挡住，不需要局部 Style。
			_chrome = new HackButtonChrome (this, HackThickness);
			_chrome.SetIsSourceShrink (IsSourceShrink);
			AddVisualChild (_chrome.Art);
			AddVisualChild (_chrome.Content);
			AddLogicalChild (_chrome.Art);
			AddLogicalChild (_chrome.Content);
			HackButtonChrome.WatchState (this, delegate { UpdateArt (); });
			IsEnabledChanged += delegate { UpdateArt (); };
			Loaded += delegate { RefreshOwnerStateTracking (); };
			Unloaded += delegate { _ownerStateSource = null; HackButtonStateSource.Attach (this, null, UpdateArt); };
			Checked += delegate { UpdateArt (); };
			Unchecked += delegate { UpdateArt (); };
			Indeterminate += delegate { UpdateArt (); };
			UpdateArt ();
		}
		protected override int VisualChildrenCount { get { return _templateActive ? base.VisualChildrenCount : _chrome.VisualChildrenCount; } }
		protected override Visual GetVisualChild (int index) { return _templateActive ? base.GetVisualChild (index) : _chrome.GetVisualChild (index); }
		protected override Size MeasureOverride (Size availableSize) { return _templateActive ? base.MeasureOverride (availableSize) : _chrome.Measure (availableSize, Padding); }
		protected override Size ArrangeOverride (Size finalSize) { return _templateActive ? base.ArrangeOverride (finalSize) : _chrome.Arrange (finalSize, Padding); }
		protected override void OnIsPressedChanged (DependencyPropertyChangedEventArgs e) { base.OnIsPressedChanged (e); UpdateArt (); }
		internal void UpdateArt ()
		{
			ImageSource source = PickSource ();
			SetValue (CurrentSourcePropertyKey, source);
			if (!_templateActive && _chrome != null) _chrome.SetSource (source, TransitionDuration, TransitionEasing);
			HackButtonContentState.RefreshLinkedContent (_contentStateSource);
		}
		void IHackButtonStateTarget.RefreshFromOwner () { UpdateArt (); }
		protected override void OnVisualParentChanged (DependencyObject oldParent)
		{
			base.OnVisualParentChanged (oldParent);
			RefreshOwnerStateTracking ();
		}
		public override void OnApplyTemplate ()
		{
			base.OnApplyTemplate ();
			if (Template != null && !_templateActive)
			{
				// 用户提供了 ControlTemplate：模板接管视觉树，撤掉内部 chrome 的两个视觉子级。
				_templateActive = true;
				RemoveVisualChild (_chrome.Art);
				RemoveVisualChild (_chrome.Content);
				RemoveLogicalChild (_chrome.Art);
				RemoveLogicalChild (_chrome.Content);
			}
			UpdateArt ();
		}
		protected override void OnContentChanged (object oldContent, object newContent)
		{
			base.OnContentChanged (oldContent, newContent);
			RefreshContentStateTracking ();
		}
		private static void OnTrackContentStateChanged (DependencyObject d, DependencyPropertyChangedEventArgs e) { ((HackToggleButton)d).RefreshContentStateTracking (); }
		private void RefreshContentStateTracking ()
		{
			ButtonBase source = TrackContentState ? Content as ButtonBase : null;
			if (ReferenceEquals (source, _contentStateSource)) return;
			if (_contentStateSource != null && _contentStateHandler != null)
			{
				HackButtonContentState.Detach (_contentStateSource, _contentStateHandler);
				HackButtonContentState.Unlink (_contentStateSource);
			}
			_contentStateSource = source;
			if (source != null)
			{
				if (_contentStateHandler == null) _contentStateHandler = delegate { UpdateArt (); };
				HackButtonContentState.Attach (source, _contentStateHandler);
				HackButtonContentState.LinkToOwner (source, this);
			}
			UpdateArt ();
		}
		private bool ContentPressed { get { return _contentStateSource != null && _contentStateSource.IsPressed; } }
		private bool ContentHover { get { return _contentStateSource != null && _contentStateSource.IsMouseOver; } }
		private bool ContentFocused { get { return _contentStateSource != null && _contentStateSource.IsKeyboardFocused; } }

		/// <summary>
		/// 按当前交互状态挑选背景图：禁用 &gt; 按下 &gt; 悬停 &gt; 焦点 &gt; 常态。
		/// <para>
		/// 勾选态自成一套：只要给了任意一张 Checked*，勾选时缺的那一张就退回
		/// <see cref="CheckedNormalSource"/>（再退回 <see cref="ActiveSource"/>、<see cref="NormalSource"/>），
		/// <b>不会</b>掉进未勾选那套图里 —— 否则勾选态会显示未勾选的悬停/焦点外观。
		/// 一张 Checked* 都不给时，沿用"勾选看起来像按下"的旧行为。
		/// </para>
		/// </summary>
		protected virtual ImageSource PickSource ()
		{
			bool on = IsChecked == true;
			UIElement stateSource = TrackOwnerState ? _ownerStateSource : null;
			if (TrackOwnerState && stateSource == null)
			{
				// Loaded 之前 Parent 可能还没就绪，这里再做一次惰性解析
				stateSource = ResolveOwnerStateSource ();
				if (stateSource != null)
				{
					_ownerStateSource = stateSource;
					HackButtonStateSource.Attach (this, stateSource, UpdateArt);
				}
			}
			bool pressed;
			bool hover;
			bool focused;
			bool disabled = !IsEnabled;
			if (stateSource != null)
			{
				pressed = HackButtonStateSource.IsPressed (this);
				hover = HackButtonStateSource.IsHovered (this);
				focused = HackButtonStateSource.IsFocused (this);
				disabled = disabled || HackButtonStateSource.IsDisabled (this);
			}
			else
			{
				pressed = IsPressed || ContentPressed || HackButtonContentState.OwnerPressed (this);
				hover = IsMouseOver || ContentHover || HackButtonContentState.OwnerHover (this);
				focused = IsKeyboardFocused || ContentFocused || HackButtonContentState.OwnerFocused (this);
				disabled = disabled || HackButtonContentState.OwnerDisabled (this);
			}

			if (on && HasCheckedArt)
			{
				ImageSource baseline = CheckedNormalSource ?? ActiveSource ?? NormalSource;
				if (disabled) return CheckedDisabledSource ?? baseline;
				if (pressed) return CheckedActiveSource ?? baseline;
				if (hover) return CheckedHoverSource ?? baseline;
				if (focused) return CheckedFocusSource ?? baseline;
				return baseline;
			}

			ImageSource resting = on ? (ActiveSource ?? NormalSource) : NormalSource;
			if (disabled) return DisabledSource ?? resting;
			if (pressed) return ActiveSource ?? HoverSource ?? resting;
			if (hover) return HoverSource ?? resting;
			if (focused) return FocusSource ?? HoverSource ?? resting;
			return resting;
		}

		/// <summary>是否至少提供了一张 Checked* 图；决定勾选态用独立的一套还是沿用未勾选那套。</summary>
		private bool HasCheckedArt
		{
			get
			{
				return CheckedNormalSource != null
					|| CheckedHoverSource != null
					|| CheckedActiveSource != null
					|| CheckedFocusSource != null
					|| CheckedDisabledSource != null;
			}
		}

		private static void OnArtChanged (DependencyObject d, DependencyPropertyChangedEventArgs e) { ((HackToggleButton)d).UpdateArt (); }
		public static readonly DependencyProperty NormalSourceProperty = DependencyProperty.Register (nameof (NormalSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>未勾选、无交互时的背景图。</summary>
		public ImageSource NormalSource { get { return (ImageSource)GetValue (NormalSourceProperty); } set { SetValue (NormalSourceProperty, value); } }
		public static readonly DependencyProperty HoverSourceProperty = DependencyProperty.Register (nameof (HoverSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>鼠标悬停时的背景图；为 null 时退回当前静止态。</summary>
		public ImageSource HoverSource { get { return (ImageSource)GetValue (HoverSourceProperty); } set { SetValue (HoverSourceProperty, value); } }
		public static readonly DependencyProperty ActiveSourceProperty = DependencyProperty.Register (nameof (ActiveSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>按下时的背景图，同时用作勾选后的静止态；为 null 时退回 <see cref="HoverSource"/>，再退回静止态。</summary>
		public ImageSource ActiveSource { get { return (ImageSource)GetValue (ActiveSourceProperty); } set { SetValue (ActiveSourceProperty, value); } }
		public static readonly DependencyProperty FocusSourceProperty = DependencyProperty.Register (nameof (FocusSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>键盘焦点时的背景图；为 null 时退回 <see cref="HoverSource"/>，再退回静止态。</summary>
		public ImageSource FocusSource { get { return (ImageSource)GetValue (FocusSourceProperty); } set { SetValue (FocusSourceProperty, value); } }
		public static readonly DependencyProperty DisabledSourceProperty = DependencyProperty.Register (nameof (DisabledSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>禁用时的背景图；为 null 时退回当前静止态。</summary>
		public ImageSource DisabledSource { get { return (ImageSource)GetValue (DisabledSourceProperty); } set { SetValue (DisabledSourceProperty, value); } }
		public static readonly DependencyProperty HackThicknessProperty = DependencyProperty.Register (nameof (HackThickness), typeof (Thickness), typeof (HackToggleButton), new FrameworkPropertyMetadata (new Thickness (0), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnHackThicknessChanged));
		/// <summary>九宫格切片（Left, Top, Right, Bottom），单位为图像像素。与 <see cref="HackImage.HackThickness"/> 含义一致。</summary>
		public Thickness HackThickness { get { return (Thickness)GetValue (HackThicknessProperty); } set { SetValue (HackThicknessProperty, value); } }
		private static void OnHackThicknessChanged (DependencyObject d, DependencyPropertyChangedEventArgs e) { var c = (HackToggleButton)d; if (c._chrome != null) c._chrome.SetHackThickness ((Thickness)e.NewValue); }

		/// <summary>状态切换时背景图的交叉淡入时长；默认 TimeSpan.Zero，即立即切换。</summary>
		public Duration TransitionDuration { get { return (Duration)GetValue (TransitionDurationProperty); } set { SetValue (TransitionDurationProperty, value); } }


		public static readonly DependencyProperty TrackContentStateProperty = DependencyProperty.Register (nameof (TrackContentState), typeof (bool), typeof (HackToggleButton), new PropertyMetadata (false, OnTrackContentStateChanged));
		/// <summary>
		/// 为 true 且 Content 是 <see cref="ButtonBase"/> 时，把子按钮的悬停 / 按下 / 键盘焦点叠加到本控件的选图上：
		/// 子按钮继续响应交互和 Click，本控件的图跟着变（状态不会被父控件吞掉）。
		/// </summary>
		public bool TrackContentState { get { return (bool)GetValue (TrackContentStateProperty); } set { SetValue (TrackContentStateProperty, value); } }

		public static readonly DependencyProperty TrackOwnerStateProperty = DependencyProperty.Register (nameof (TrackOwnerState), typeof (bool), typeof (HackToggleButton), new PropertyMetadata (false, OnTrackOwnerStateChanged));
		/// <summary>
		/// 为 true 时本控件不参与命中（IsHitTestVisible 被强制为 false），只按 TemplatedParent
		/// （没有则按 Parent）的悬停 / 按下 / 键盘焦点 / 禁用状态选图：像模板里的 Trigger 一样
		/// 只做状态切换，不会拦截外层控件的事件。
		/// </summary>
		public bool TrackOwnerState { get { return (bool)GetValue (TrackOwnerStateProperty); } set { SetValue (TrackOwnerStateProperty, value); } }
		private static void OnTrackOwnerStateChanged (DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (HackToggleButton)d;
			c.CoerceValue (UIElement.IsHitTestVisibleProperty);
			c.RefreshOwnerStateTracking ();
		}
		private static object CoerceIsHitTestVisible (DependencyObject d, object baseValue)
		{
			return ((HackToggleButton)d).TrackOwnerState ? false : baseValue;
		}
		private void RefreshOwnerStateTracking ()
		{
			UIElement source = ResolveOwnerStateSource ();
			if (ReferenceEquals (source, _ownerStateSource)) return;
			_ownerStateSource = source;
			HackButtonStateSource.Attach (this, source, UpdateArt);
			UpdateArt ();
		}
		private UIElement ResolveOwnerStateSource ()
		{
			return TrackOwnerState ? (TemplatedParent as UIElement ?? Parent as UIElement) : null;
		}

		public static readonly DependencyProperty IsSourceShrinkProperty = DependencyProperty.Register (nameof (IsSourceShrink), typeof (bool), typeof (HackToggleButton), new PropertyMetadata (true, OnIsSourceShrinkChanged));
		/// <summary>
		/// 源图像素小于九宫格切片之和时，是否退化为整图拉伸（默认 true，按钮不会因为图太小而什么都不画）。
		/// 转发给内部 HackImage 的同名属性；false 时整图清空。
		/// </summary>
		public bool IsSourceShrink { get { return (bool)GetValue (IsSourceShrinkProperty); } set { SetValue (IsSourceShrinkProperty, value); } }
		private static void OnIsSourceShrinkChanged (DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (HackToggleButton)d;
			if (c._chrome != null) c._chrome.SetIsSourceShrink ((bool)e.NewValue);
		}

		private static readonly DependencyPropertyKey CurrentSourcePropertyKey = DependencyProperty.RegisterReadOnly (nameof (CurrentSource), typeof (ImageSource), typeof (HackToggleButton), new PropertyMetadata (null));
		public static readonly DependencyProperty CurrentSourceProperty = CurrentSourcePropertyKey.DependencyProperty;
		/// <summary>
		/// 当前状态下选中的图片（只读）。自定义 ControlTemplate 里用 HackImage 绑定它即可，
		/// 需要过渡时把它绑到 HackImageTransitions.To 并设置 Duration。
		/// </summary>
		public ImageSource CurrentSource { get { return (ImageSource)GetValue (CurrentSourceProperty); } }
		public static readonly DependencyProperty TransitionDurationProperty = DependencyProperty.Register (nameof (TransitionDuration), typeof (Duration), typeof (HackToggleButton), new PropertyMetadata (new Duration (TimeSpan.Zero)));
		/// <summary>交叉淡入使用的缓动函数；为 null 时线性。</summary>
		public IEasingFunction TransitionEasing { get { return (IEasingFunction)GetValue (TransitionEasingProperty); } set { SetValue (TransitionEasingProperty, value); } }
		public static readonly DependencyProperty TransitionEasingProperty = DependencyProperty.Register (nameof (TransitionEasing), typeof (IEasingFunction), typeof (HackToggleButton), new PropertyMetadata (null));

		/// <summary>勾选且无交互时的背景图；为 null 时退回 <see cref="ActiveSource"/>，再退回 <see cref="NormalSource"/>。</summary>
		public ImageSource CheckedNormalSource { get { return (ImageSource)GetValue (CheckedNormalSourceProperty); } set { SetValue (CheckedNormalSourceProperty, value); } }
		public static readonly DependencyProperty CheckedNormalSourceProperty = DependencyProperty.Register (nameof (CheckedNormalSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>勾选且悬停时的背景图；为 null 时退回 <see cref="HoverSource"/>。</summary>
		public ImageSource CheckedHoverSource { get { return (ImageSource)GetValue (CheckedHoverSourceProperty); } set { SetValue (CheckedHoverSourceProperty, value); } }
		public static readonly DependencyProperty CheckedHoverSourceProperty = DependencyProperty.Register (nameof (CheckedHoverSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>勾选且按下时的背景图；为 null 时退回 <see cref="ActiveSource"/>。</summary>
		public ImageSource CheckedActiveSource { get { return (ImageSource)GetValue (CheckedActiveSourceProperty); } set { SetValue (CheckedActiveSourceProperty, value); } }
		public static readonly DependencyProperty CheckedActiveSourceProperty = DependencyProperty.Register (nameof (CheckedActiveSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>勾选且有键盘焦点时的背景图；为 null 时退回 <see cref="FocusSource"/>。</summary>
		public ImageSource CheckedFocusSource { get { return (ImageSource)GetValue (CheckedFocusSourceProperty); } set { SetValue (CheckedFocusSourceProperty, value); } }
		public static readonly DependencyProperty CheckedFocusSourceProperty = DependencyProperty.Register (nameof (CheckedFocusSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>勾选且禁用时的背景图；为 null 时退回 <see cref="DisabledSource"/>。</summary>
		public ImageSource CheckedDisabledSource { get { return (ImageSource)GetValue (CheckedDisabledSourceProperty); } set { SetValue (CheckedDisabledSourceProperty, value); } }
		public static readonly DependencyProperty CheckedDisabledSourceProperty = DependencyProperty.Register (nameof (CheckedDisabledSource), typeof (ImageSource), typeof (HackToggleButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
	}
}
