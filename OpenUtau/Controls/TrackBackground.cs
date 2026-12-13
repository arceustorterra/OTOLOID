using System;
using System.Linq;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using OpenUtau.Core;
using OpenUtau.Core.Util;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace OpenUtau.App.Controls {
    class TrackBackground : TemplatedControl {
        /// <summary>How far across the keyboard a black key reaches.</summary>
        public const double BlackKeyRatio = 0.6;

        public static readonly DirectProperty<TrackBackground, double> TrackHeightProperty =
            AvaloniaProperty.RegisterDirect<TrackBackground, double>(
                nameof(TrackHeight),
                o => o.TrackHeight,
                (o, v) => o.TrackHeight = v);
        public static readonly DirectProperty<TrackBackground, double> TrackOffsetProperty =
            AvaloniaProperty.RegisterDirect<TrackBackground, double>(
                nameof(TrackOffset),
                o => o.TrackOffset,
                (o, v) => o.TrackOffset = v);
        public static readonly DirectProperty<TrackBackground, bool> IsPianoRollProperty =
            AvaloniaProperty.RegisterDirect<TrackBackground, bool>(
                nameof(IsPianoRoll),
                o => o.IsPianoRoll,
                (o, v) => o.IsPianoRoll = v);
        public static readonly DirectProperty<TrackBackground, bool> IsKeyboardProperty =
            AvaloniaProperty.RegisterDirect<TrackBackground, bool>(
                nameof(IsKeyboard),
                o => o.IsKeyboard,
                (o, v) => o.IsKeyboard = v);
        public static readonly DirectProperty<TrackBackground, int> KeyProperty =
            AvaloniaProperty.RegisterDirect<TrackBackground, int>(
                nameof(Key),
                o => o.Key,
                (o, v) => o.Key = v);

        public double TrackHeight {
            get => _trackHeight;
            private set => SetAndRaise(TrackHeightProperty, ref _trackHeight, value);
        }
        public double TrackOffset {
            get => _trackOffset;
            private set => SetAndRaise(TrackOffsetProperty, ref _trackOffset, value);
        }
        public bool IsPianoRoll {
            get => _isPianoRoll;
            set => SetAndRaise(IsPianoRollProperty, ref _isPianoRoll, value);
        }
        public bool IsKeyboard {
            get => _isKeyboard;
            set => SetAndRaise(IsPianoRollProperty, ref _isKeyboard, value);
        }
        public int Key {
            get => _key;
            set => SetAndRaise(KeyProperty, ref _key, value);
        }

        private double _trackHeight;
        private double _trackOffset;
        private bool _isPianoRoll;
        private bool _isKeyboard;
        private int _key;

        public TrackBackground() {
            MessageBus.Current.Listen<ThemeChangedEvent>()
                .Subscribe(e => InvalidateVisual());
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) {
            base.OnPropertyChanged(change);
            if (change.Property == TrackHeightProperty ||
                change.Property == TrackOffsetProperty ||
                change.Property == ForegroundProperty ||
                change.Property == KeyProperty) {
                InvalidateVisual();
            }
        }

        int mod(int a, int b){
            return (a % b + b) % b;
        }

        public override void Render(DrawingContext context) {
            if (TrackHeight == 0) {
                return;
            }
            int track = (int)TrackOffset;
            double top = TrackHeight * (track - TrackOffset);
            string[] degreeNames;
            switch(Preferences.Default.DegreeStyle){
                case 1:
                    degreeNames = MusicMath.Solfeges;
                    break;
                case 2:
                    degreeNames = MusicMath.NumberedNotations;
                    break;
                default:
                    degreeNames = Enumerable.Repeat("", 12).ToArray();
                    break;
            }
            if (IsKeyboard) {
                RenderKeyboard(context, track, top, degreeNames);
                return;
            }
            while (top < Bounds.Height) {
                bool isAltTrack = IsAltTrack(track) ^ ThemeManager.IsDarkMode;
                context.DrawRectangle(
                    isAltTrack ? Foreground : Background,
                    null,
                    new Rect(0, (int)top, Bounds.Width, TrackHeight));
                track++;
                top += TrackHeight;
            }
        }

        /// <summary>
        /// Draws a piano keyboard on its side. Every semitone keeps one row, so keys line up with the
        /// notes; white keys meet halfway across the row of the black key between them.
        /// </summary>
        private void RenderKeyboard(DrawingContext context, int track, double top, string[] degreeNames) {
            double width = Bounds.Width;
            double blackWidth = Math.Round(width * BlackKeyRatio);
            var line = ThemeManager.NeutralAccentPenSemi;
            for (; top < Bounds.Height; track++, top += TrackHeight) {
                int tone = ViewConstants.MaxTone - 1 - track;
                if (tone < 0) {
                    break;
                }
                double y = Math.Round(top);
                double bottom = Math.Round(top + TrackHeight);
                bool isBlack = MusicMath.IsBlackKey(tone);
                if (isBlack) {
                    double middle = Math.Round(top + TrackHeight / 2);
                    context.DrawRectangle(WhiteKeyFill(tone + 1), null, new Rect(0, y, width, middle - y));
                    context.DrawRectangle(WhiteKeyFill(tone - 1), null, new Rect(0, middle, width, bottom - middle));
                    context.DrawLine(line, new Point(0, middle + 0.5), new Point(width, middle + 0.5));
                    context.DrawRectangle(ThemeManager.BlackKeyBrush, null,
                        new RoundedRect(new Rect(0, y, blackWidth, bottom - y), new CornerRadius(0, 3, 3, 0)));
                } else {
                    context.DrawRectangle(WhiteKeyFill(tone), null, new Rect(0, y, width, bottom - y));
                    // B and C, and E and F, meet with no black key between them.
                    if (tone % 12 == 0 || tone % 12 == 5) {
                        context.DrawLine(line, new Point(0, bottom - 0.5), new Point(width, bottom - 0.5));
                    }
                }
                if (TrackHeight < 12) {
                    // Too small for every name: keep the Cs as landmarks.
                    if (tone % 12 == 0 && TrackHeight >= 8) {
                        DrawKeyText(context, MusicMath.GetToneName(tone), ThemeManager.CenterKeyNameBrush, 9, true, width - 4, top);
                    }
                    continue;
                }
                var brush = isBlack ? ThemeManager.BlackKeyNameBrush
                    : MusicMath.IsCenterKey(tone) ? ThemeManager.CenterKeyNameBrush
                    : ThemeManager.WhiteKeyNameBrush;
                DrawKeyText(context, MusicMath.GetToneName(tone), brush, isBlack ? 9 : 11, MusicMath.IsCenterKey(tone),
                    (isBlack ? blackWidth : width) - 4, top);
                //scale degree display
                var degreeName = degreeNames[mod(tone - Key, 12)];
                if (degreeName.Length > 0) {
                    var layout = TextLayoutCache.Get(degreeName, brush, 9);
                    using var state = context.PushTransform(Matrix.CreateTranslation(3, (int)(top + (TrackHeight - layout.Height) / 2)));
                    layout.Draw(context, new Point());
                }
            }
        }

        private static IBrush WhiteKeyFill(int tone) {
            return MusicMath.IsCenterKey(tone) ? ThemeManager.CenterKeyBrush : ThemeManager.WhiteKeyBrush;
        }

        private void DrawKeyText(DrawingContext context, string text, IBrush brush, double size, bool bold, double right, double top) {
            var layout = TextLayoutCache.Get(text, brush, size, bold);
            var position = new Point(right - (int)layout.Width, (int)(top + (TrackHeight - layout.Height) / 2));
            using var state = context.PushTransform(Matrix.CreateTranslation(position));
            layout.Draw(context, new Point());
        }

        private bool IsAltTrack(int track) {
            if (!IsPianoRoll) {
                return track % 2 == 1;
            }
            int tone = ViewConstants.MaxTone - 1 - track;
            if (tone < 0) {
                return false;
            }
            return MusicMath.IsBlackKey(tone);
        }
    }
}
