# Microsoft WebView2

Threadvia bundles the x64 loader and the Core and WinForms libraries from [Microsoft.Web.WebView2 1.0.4258.31](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4258.31). The build downloads these files from NuGet. The [SDK license](WebView2/LICENSE.txt) and [notices](WebView2/NOTICE.txt) are included in the executable.

构建脚本从 NuGet 获取以上组件，并将 [SDK 许可](WebView2/LICENSE.txt)与[第三方声明](WebView2/NOTICE.txt)一并嵌入程序。运行时使用本机的 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。
