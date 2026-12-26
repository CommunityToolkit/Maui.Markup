namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class WebViewsViewModel : BaseViewModel
{
	public string PageDetailsHtml { get; } =
		"""
		<!DOCTYPE html>
		<html lang="en">
		<head>
			<meta charset="utf-8">
			<meta name="viewport" content="width=device-width, initial-scale=1">
			<meta name="color-scheme" content="light dark">
			<title>Page details</title>
			<style>
				:root { --text: #000000; --background: #ffffff; }
				@media (prefers-color-scheme: dark) { :root { --text: #fff2ea; --background: #1b1b1b; } }
				body { margin: 8px; font: 17px/1.4 system-ui, sans-serif; color: var(--text); background: var(--background); overflow-wrap: anywhere; }
			</style>
		</head>
		<body>
			<p>User agent this page sees: <strong id="userAgent"></strong></p>
			<p>The relative link <code>docs/guide.html</code> goes to <strong id="linkAddress"></strong></p>
			<script>
				document.getElementById('userAgent').textContent = navigator.userAgent;
				document.getElementById('linkAddress').textContent = new URL('docs/guide.html', document.baseURI).href;
			</script>
		</body>
		</html>
		""";
}