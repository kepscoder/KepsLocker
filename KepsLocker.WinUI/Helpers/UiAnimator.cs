using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;

namespace KepsLocker.WinUI.Helpers;

public static class UiAnimator
{
    private static CubicBezierEasingFunction EaseOutExpo(Compositor c) =>
        c.CreateCubicBezierEasingFunction(new Vector2(0.16f, 1.0f), new Vector2(0.3f, 1.0f));

    private static CubicBezierEasingFunction EaseInOutCubic(Compositor c) =>
        c.CreateCubicBezierEasingFunction(new Vector2(0.4f, 0.0f), new Vector2(0.2f, 1.0f));

    public static void PrepareHidden(UIElement element)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.Opacity = 0f;
    }

    public static void AnimateFadeIn(UIElement element, int durationMs = 340, float slideY = 12f)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var c = visual.Compositor;
        var ease = EaseOutExpo(c);
        var duration = TimeSpan.FromMilliseconds(durationMs);

        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        visual.Properties.InsertVector3("Translation", new Vector3(0f, slideY, 0f));
        visual.Opacity = 0f;

        var fade = c.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, ease);
        fade.Duration = duration;

        var slide = c.CreateVector3KeyFrameAnimation();
        slide.InsertKeyFrame(0f, new Vector3(0f, slideY, 0f));
        slide.InsertKeyFrame(1f, Vector3.Zero, ease);
        slide.Duration = duration;

        visual.StartAnimation("Opacity", fade);
        visual.StartAnimation("Translation", slide);
    }

    public static void AnimateScaleIn(FrameworkElement element, int durationMs = 450, int delayMs = 0, float fromScale = 0.84f, float fromY = 0f)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var c = visual.Compositor;
        var ease = EaseOutExpo(c);

        var w = element.ActualWidth > 0 ? (float)element.ActualWidth : 120f;
        var h = element.ActualHeight > 0 ? (float)element.ActualHeight : 120f;
        visual.CenterPoint = new Vector3(w / 2f, h / 2f, 0f);
        visual.Opacity = 0f;
        visual.Scale = new Vector3(fromScale, fromScale, 1f);

        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        visual.Properties.InsertVector3("Translation", new Vector3(0f, fromY, 0f));

        var delay = TimeSpan.FromMilliseconds(delayMs);
        var duration = TimeSpan.FromMilliseconds(durationMs);

        var fade = c.CreateScalarKeyFrameAnimation();
        fade.DelayTime = delay;
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, ease);
        fade.Duration = duration;

        var scale = c.CreateVector3KeyFrameAnimation();
        scale.DelayTime = delay;
        scale.InsertKeyFrame(0f, new Vector3(fromScale, fromScale, 1f));
        scale.InsertKeyFrame(1f, Vector3.One, ease);
        scale.Duration = duration;

        visual.StartAnimation("Opacity", fade);
        visual.StartAnimation("Scale", scale);

        if (Math.Abs(fromY) > 0.1f)
        {
            var slide = c.CreateVector3KeyFrameAnimation();
            slide.DelayTime = delay;
            slide.InsertKeyFrame(0f, new Vector3(0f, fromY, 0f));
            slide.InsertKeyFrame(1f, Vector3.Zero, ease);
            slide.Duration = duration;
            visual.StartAnimation("Translation", slide);
        }
    }

    public static void AnimateProgressBarFill(FrameworkElement barFill, int durationMs = 950, int delayMs = 260)
    {
        var visual = ElementCompositionPreview.GetElementVisual(barFill);
        var c = visual.Compositor;
        var ease = EaseInOutCubic(c);

        visual.CenterPoint = Vector3.Zero;
        visual.Scale = new Vector3(0f, 1f, 1f);

        var anim = c.CreateVector3KeyFrameAnimation();
        anim.DelayTime = TimeSpan.FromMilliseconds(delayMs);
        anim.InsertKeyFrame(0f, new Vector3(0f, 1f, 1f));
        anim.InsertKeyFrame(0.65f, new Vector3(0.78f, 1f, 1f), ease);
        anim.InsertKeyFrame(1f, Vector3.One, ease);
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);

        visual.StartAnimation("Scale", anim);
    }

    public static void AnimatePulseGlow(FrameworkElement glowElement, int durationMs = 1500)
    {
        var visual = ElementCompositionPreview.GetElementVisual(glowElement);
        var c = visual.Compositor;
        var ease = EaseInOutCubic(c);

        var w = glowElement.ActualWidth > 0 ? (float)glowElement.ActualWidth : 340f;
        var h = glowElement.ActualHeight > 0 ? (float)glowElement.ActualHeight : 340f;
        visual.CenterPoint = new Vector3(w / 2f, h / 2f, 0f);

        var scale = c.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0f, new Vector3(0.45f, 0.45f, 1f));
        scale.InsertKeyFrame(0.45f, new Vector3(1.16f, 1.16f, 1f), ease);
        scale.InsertKeyFrame(0.75f, new Vector3(0.96f, 0.96f, 1f), ease);
        scale.InsertKeyFrame(1f, new Vector3(1.06f, 1.06f, 1f), ease);
        scale.Duration = TimeSpan.FromMilliseconds(durationMs);

        var fade = c.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(0.35f, 1f, ease);
        fade.InsertKeyFrame(0.70f, 0.65f, ease);
        fade.InsertKeyFrame(1f, 0.9f, ease);
        fade.Duration = TimeSpan.FromMilliseconds(durationMs);

        visual.StartAnimation("Scale", scale);
        visual.StartAnimation("Opacity", fade);
    }

    public static void AnimateLogoHero(FrameworkElement logoElement, int durationMs = 1450)
    {
        var visual = ElementCompositionPreview.GetElementVisual(logoElement);
        var c = visual.Compositor;
        var easeOut = EaseOutExpo(c);
        var easeInOut = EaseInOutCubic(c);

        var w = logoElement.ActualWidth > 0 ? (float)logoElement.ActualWidth : 148f;
        var h = logoElement.ActualHeight > 0 ? (float)logoElement.ActualHeight : 148f;
        visual.CenterPoint = new Vector3(w / 2f, h / 2f, 0f);
        visual.Opacity = 0f;
        visual.Scale = new Vector3(0.42f, 0.42f, 1f);

        var fade = c.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(0.28f, 1f, easeOut);
        fade.InsertKeyFrame(1f, 1f);
        fade.Duration = TimeSpan.FromMilliseconds(durationMs);

        var scale = c.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0f, new Vector3(0.42f, 0.42f, 1f));
        scale.InsertKeyFrame(0.38f, new Vector3(1.09f, 1.09f, 1f), easeOut);
        scale.InsertKeyFrame(0.60f, new Vector3(0.98f, 0.98f, 1f), easeInOut);
        scale.InsertKeyFrame(0.82f, new Vector3(1.03f, 1.03f, 1f), easeInOut);
        scale.InsertKeyFrame(1f, Vector3.One, easeInOut);
        scale.Duration = TimeSpan.FromMilliseconds(durationMs);

        visual.StartAnimation("Opacity", fade);
        visual.StartAnimation("Scale", scale);
    }

    public static void OpenOverlay(FrameworkElement backdrop, FrameworkElement card)
    {
        var cardVisual = ElementCompositionPreview.GetElementVisual(card);
        cardVisual.Opacity = 0f;

        var bgVisual = ElementCompositionPreview.GetElementVisual(backdrop);
        bgVisual.Opacity = 0f;
        backdrop.Visibility = Visibility.Visible;

        var c = bgVisual.Compositor;
        var ease = EaseOutExpo(c);

        var bgFade = c.CreateScalarKeyFrameAnimation();
        bgFade.InsertKeyFrame(0f, 0f);
        bgFade.InsertKeyFrame(1f, 1f, ease);
        bgFade.Duration = TimeSpan.FromMilliseconds(220);
        bgVisual.StartAnimation("Opacity", bgFade);

        if (card.ActualWidth > 0 && card.ActualHeight > 0)
        {
            AnimateScaleIn(card, durationMs: 320, delayMs: 0, fromScale: 0.93f, fromY: 16f);
        }
        else
        {
            void OnSizeChanged(object s, SizeChangedEventArgs e)
            {
                card.SizeChanged -= OnSizeChanged;
                AnimateScaleIn(card, durationMs: 320, delayMs: 0, fromScale: 0.93f, fromY: 16f);
            }
            card.SizeChanged += OnSizeChanged;
        }
    }

    public static async Task CloseOverlayAsync(FrameworkElement backdrop, FrameworkElement? card = null, int durationMs = 200)
    {
        if (backdrop.Visibility != Visibility.Visible) return;

        var bgVisual = ElementCompositionPreview.GetElementVisual(backdrop);
        var c = bgVisual.Compositor;
        var ease = EaseInOutCubic(c);
        var duration = TimeSpan.FromMilliseconds(durationMs);

        var bgFade = c.CreateScalarKeyFrameAnimation();
        bgFade.InsertKeyFrame(0f, bgVisual.Opacity);
        bgFade.InsertKeyFrame(1f, 0f, ease);
        bgFade.Duration = duration;
        bgVisual.StartAnimation("Opacity", bgFade);

        if (card is not null)
        {
            var cardVisual = ElementCompositionPreview.GetElementVisual(card);
            var w = card.ActualWidth > 0 ? (float)card.ActualWidth : 400f;
            var h = card.ActualHeight > 0 ? (float)card.ActualHeight : 300f;
            cardVisual.CenterPoint = new Vector3(w / 2f, h / 2f, 0f);

            var scale = c.CreateVector3KeyFrameAnimation();
            scale.InsertKeyFrame(0f, Vector3.One);
            scale.InsertKeyFrame(1f, new Vector3(0.95f, 0.95f, 1f), ease);
            scale.Duration = duration;
            cardVisual.StartAnimation("Scale", scale);
        }

        await Task.Delay(durationMs).ConfigureAwait(true);
        backdrop.Visibility = Visibility.Collapsed;
        bgVisual.Opacity = 1f;
        if (card is not null)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(card, true);
            var cardVisual = ElementCompositionPreview.GetElementVisual(card);
            cardVisual.Scale = Vector3.One;
            cardVisual.Opacity = 1f;
            cardVisual.Properties.InsertVector3("Translation", Vector3.Zero);
        }
    }
}
