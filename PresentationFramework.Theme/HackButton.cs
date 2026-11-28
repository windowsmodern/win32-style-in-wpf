using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace System.Windows.Controls
{
	/// <summary>
	/// 用五张九宫格图（Normal / Hover / Active / Focus / Disabled）自绘背景的按钮。
	/// 与 HackImage 一样，<see cref="HackThickness"/> 指定九宫格切片，图像四角固定、边单向拉伸、中心双向拉伸。
	/// 本控件不依赖主题字典，也不参与主题样式；背景和状态全部由下面五个属性决定。
	/// 内容布局与普通 Button 相同：内容 + Padding，且对齐方式取 HorizontalContentAlignment/VerticalContentAlignment。
	/// </summary>
	public class HackButton: Button, IHackButtonStateTarget
	{
		private readonly HackButtonChrome _chrome;
		private ButtonBase _contentStateSource;
		private UIElement _ownerStateSource;
		private bool _templateActive;
		private EventHandler _contentStateHandler;
		static HackButton ()
		{
			DefaultStyleKeyProperty.OverrideMetadata (typeof (HackButton), new FrameworkPropertyMetadata (typeof (HackButton)));
			// TrackOwnerState 打开时强制不参与命中，事件交给 TemplatedParent / Parent
			IsHitTestVisibleProperty.OverrideMetadata (typeof (HackButton), new FrameworkPropertyMetadata (true, null, CoerceIsHitTestVisible));
		}
		public HackButton ()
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
		private static void OnTrackContentStateChanged (DependencyObject d, DependencyPropertyChangedEventArgs e) { ((HackButton)d).RefreshContentStateTracking (); }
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

		/// <summary>按当前交互状态挑选背景图。子类可改写（如 ToggleButton 追加 Checked 状态）。</summary>
		protected virtual ImageSource PickSource ()
		{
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
			if (disabled) return DisabledSource ?? NormalSource;
			if (pressed) return ActiveSource ?? HoverSource ?? NormalSource;
			if (hover) return HoverSource ?? NormalSource;
			if (focused) return FocusSource ?? HoverSource ?? NormalSource;
			return NormalSource;
		}

		private static void OnArtChanged (DependencyObject d, DependencyPropertyChangedEventArgs e) { ((HackButton)d).UpdateArt (); }
		public static readonly DependencyProperty NormalSourceProperty = DependencyProperty.Register (nameof (NormalSource), typeof (ImageSource), typeof (HackButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>常态背景图。</summary>
		public ImageSource NormalSource { get { return (ImageSource)GetValue (NormalSourceProperty); } set { SetValue (NormalSourceProperty, value); } }
		public static readonly DependencyProperty HoverSourceProperty = DependencyProperty.Register (nameof (HoverSource), typeof (ImageSource), typeof (HackButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>鼠标悬停时的背景图；为 null 时退回 <see cref="NormalSource"/>。</summary>
		public ImageSource HoverSource { get { return (ImageSource)GetValue (HoverSourceProperty); } set { SetValue (HoverSourceProperty, value); } }
		public static readonly DependencyProperty ActiveSourceProperty = DependencyProperty.Register (nameof (ActiveSource), typeof (ImageSource), typeof (HackButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>按下时的背景图；为 null 时退回 <see cref="HoverSource"/>，再退回 <see cref="NormalSource"/>。</summary>
		public ImageSource ActiveSource { get { return (ImageSource)GetValue (ActiveSourceProperty); } set { SetValue (ActiveSourceProperty, value); } }
		public static readonly DependencyProperty FocusSourceProperty = DependencyProperty.Register (nameof (FocusSource), typeof (ImageSource), typeof (HackButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>键盘焦点时的背景图；为 null 时退回 <see cref="HoverSource"/>，再退回 <see cref="NormalSource"/>。</summary>
		public ImageSource FocusSource { get { return (ImageSource)GetValue (FocusSourceProperty); } set { SetValue (FocusSourceProperty, value); } }
		public static readonly DependencyProperty DisabledSourceProperty = DependencyProperty.Register (nameof (DisabledSource), typeof (ImageSource), typeof (HackButton), new FrameworkPropertyMetadata (null, FrameworkPropertyMetadataOptions.AffectsRender, OnArtChanged));
		/// <summary>禁用时的背景图；为 null 时退回 <see cref="NormalSource"/>。</summary>
		public ImageSource DisabledSource { get { return (ImageSource)GetValue (DisabledSourceProperty); } set { SetValue (DisabledSourceProperty, value); } }
		public static readonly DependencyProperty HackThicknessProperty = DependencyProperty.Register (nameof (HackThickness), typeof (Thickness), typeof (HackButton), new FrameworkPropertyMetadata (new Thickness (0), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnHackThicknessChanged));
		/// <summary>九宫格切片（Left, Top, Right, Bottom），单位为图像像素。与 <see cref="HackImage.HackThickness"/> 含义一致。</summary>
		public Thickness HackThickness { get { return (Thickness)GetValue (HackThicknessProperty); } set { SetValue (HackThicknessProperty, value); } }
		private static void OnHackThicknessChanged (DependencyObject d, DependencyPropertyChangedEventArgs e) { var c = (HackButton)d; if (c._chrome != null) c._chrome.SetHackThickness ((Thickness)e.NewValue); }

		/// <summary>状态切换时背景图的交叉淡入时长；默认 TimeSpan.Zero，即立即切换。</summary>
		public Duration TransitionDuration { get { return (Duration)GetValue (TransitionDurationProperty); } set { SetValue (TransitionDurationProperty, value); } }

		public static readonly DependencyProperty TrackContentStateProperty = DependencyProperty.Register (nameof (TrackContentState), typeof (bool), typeof (HackButton), new PropertyMetadata (false, OnTrackContentStateChanged));
		/// <summary>
		/// 为 true 且 Content 是 <see cref="ButtonBase"/> 时，把子按钮的悬停 / 按下 / 键盘焦点叠加到本控件的选图上：
		/// 子按钮继续响应交互和 Click，本控件的图跟着变（状态不会被父控件吞掉）。
		/// </summary>
		public bool TrackContentState { get { return (bool)GetValue (TrackContentStateProperty); } set { SetValue (TrackContentStateProperty, value); } }

		public static readonly DependencyProperty TrackOwnerStateProperty = DependencyProperty.Register (nameof (TrackOwnerState), typeof (bool), typeof (HackButton), new PropertyMetadata (false, OnTrackOwnerStateChanged));
		/// <summary>
		/// 为 true 时本控件不参与命中（IsHitTestVisible 被强制为 false），只按 TemplatedParent
		/// （没有则按 Parent）的悬停 / 按下 / 键盘焦点 / 禁用状态选图：像模板里的 Trigger 一样
		/// 只做状态切换，不会拦截外层控件的事件。
		/// </summary>
		public bool TrackOwnerState { get { return (bool)GetValue (TrackOwnerStateProperty); } set { SetValue (TrackOwnerStateProperty, value); } }
		private static void OnTrackOwnerStateChanged (DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (HackButton)d;
			c.CoerceValue (UIElement.IsHitTestVisibleProperty);
			c.RefreshOwnerStateTracking ();
		}
		private static object CoerceIsHitTestVisible (DependencyObject d, object baseValue)
		{
			return ((HackButton)d).TrackOwnerState ? false : baseValue;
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

		public static readonly DependencyProperty IsSourceShrinkProperty = DependencyProperty.Register (nameof (IsSourceShrink), typeof (bool), typeof (HackButton), new PropertyMetadata (true, OnIsSourceShrinkChanged));
		/// <summary>
		/// 源图像素小于九宫格切片之和时，是否退化为整图拉伸（默认 true，按钮不会因为图太小而什么都不画）。
		/// 转发给内部 HackImage 的同名属性；false 时整图清空。
		/// </summary>
		public bool IsSourceShrink { get { return (bool)GetValue (IsSourceShrinkProperty); } set { SetValue (IsSourceShrinkProperty, value); } }
		private static void OnIsSourceShrinkChanged (DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (HackButton)d;
			if (c._chrome != null) c._chrome.SetIsSourceShrink ((bool)e.NewValue);
		}

		private static readonly DependencyPropertyKey CurrentSourcePropertyKey = DependencyProperty.RegisterReadOnly (nameof (CurrentSource), typeof (ImageSource), typeof (HackButton), new PropertyMetadata (null));
		public static readonly DependencyProperty CurrentSourceProperty = CurrentSourcePropertyKey.DependencyProperty;
		/// <summary>
		/// 当前状态下选中的图片（只读）。自定义 ControlTemplate 里用 HackImage 绑定它即可，
		/// 需要过渡时把它绑到 HackImageTransitions.To 并设置 Duration。
		/// </summary>
		public ImageSource CurrentSource { get { return (ImageSource)GetValue (CurrentSourceProperty); } }
		public static readonly DependencyProperty TransitionDurationProperty = DependencyProperty.Register (nameof (TransitionDuration), typeof (Duration), typeof (HackButton), new PropertyMetadata (new Duration (TimeSpan.Zero)));
		/// <summary>交叉淡入使用的缓动函数；为 null 时线性。</summary>
		public IEasingFunction TransitionEasing { get { return (IEasingFunction)GetValue (TransitionEasingProperty); } set { SetValue (TransitionEasingProperty, value); } }
		public static readonly DependencyProperty TransitionEasingProperty = DependencyProperty.Register (nameof (TransitionEasing), typeof (IEasingFunction), typeof (HackButton), new PropertyMetadata (null));
	}
}
