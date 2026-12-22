using Microsoft.Extensions.Logging;

namespace Tonight;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		#if ANDROID
        Microsoft.Maui.Handlers.ScrollViewHandler.Mapper
            .AppendToMapping(
                "TonightScrollBars",
                (handler, view) =>
                {
                    if (view is Microsoft.Maui.Controls.ScrollView scrollView &&
                        scrollView.VerticalScrollBarVisibility ==
                            Microsoft.Maui.ScrollBarVisibility.Never)
                    {
                        handler.PlatformView.VerticalScrollBarEnabled = false;
                    }
                    else
                    {
                        StyleScrollbar(handler.PlatformView);
                    }
                });

        Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler.Mapper
            .AppendToMapping(
                "TonightScrollBars",
                (handler, view) =>
                {
                    StyleScrollbar(handler.PlatformView);
                });

        static void StyleScrollbar(Android.Views.View nativeView)
        {
            nativeView.VerticalScrollBarEnabled = true;

            nativeView.ScrollbarFadingEnabled = false;

            float density = nativeView.Resources?
                .DisplayMetrics?.Density ?? 1f;

            nativeView.ScrollBarSize = Math.Max(
                1, (int)Math.Round(6 * density));

            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                nativeView.VerticalScrollbarThumbDrawable =
                    new Android.Graphics.Drawables.ColorDrawable(
                        Android.Graphics.Color.ParseColor("#E4B45C"));

                nativeView.VerticalScrollbarTrackDrawable =
                    new Android.Graphics.Drawables.ColorDrawable(
                        Android.Graphics.Color.ParseColor("#303540"));
            }
        }
#endif

        return builder.Build();
	}
}


