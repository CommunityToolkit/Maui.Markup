namespace CommunityToolkit.Maui.Markup;

static class StrokeDashHelpers
{
	public static DoubleCollection CreateDashArray(double[] strokeDashArray)
	{
		ArgumentNullException.ThrowIfNull(strokeDashArray);

		// Android crashes when it draws a shape with a single length, and skips the last of an odd number. Written twice, the lengths draw what iOS draws
		return new(strokeDashArray.Length % 2 is 0 ? strokeDashArray : [.. strokeDashArray, .. strokeDashArray]);
	}
}