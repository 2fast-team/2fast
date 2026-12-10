using Android.Runtime;
using Project2FA.UnoApp;
using global::Uno.UI.Hosting;

namespace Project2FA.Uno.Droid
{

    [global::Android.App.ApplicationAttribute(
        Label = "@string/ApplicationName",
        Icon = "@mipmap/schluessel",
        LargeHeap = true,
        HardwareAccelerated = true,
        Theme = "@style/AppTheme",
        RequestLegacyExternalStorage = true,
        AllowBackup =false
    )]
    public class Application : global::Uno.UI.Runtime.Android.NativeApplication
    {
        public Application(IntPtr javaReference, JniHandleOwnership transfer)
            : base(javaReference, transfer)
        {
            // TODO test if logging inti is needed and working in production builds
            //App.InitializeLogging();
        }

        protected override global::Uno.UI.Hosting.UnoPlatformHost CreateHost() =>
            global::Uno.UI.Hosting.UnoPlatformHostBuilder.Create()
                .App(() => new App())
                .UseAndroid()
                .Build();
    }
}
