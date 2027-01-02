using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class InboxPage : PagesSampleContentPage
{
	readonly Action showSearch;

	public InboxPage(InboxViewModel inboxViewModel, Action showSearch) : base("Inbox")
	{
		this.showSearch = showSearch;

		this.BindingContext(inboxViewModel)
			.Content(new Grid()
				.RowDefinitions(
					(Row.Header, Auto),
					(Row.Messages, Star),
					(Row.MarkAllAsRead, Auto),
					(Row.Search, Auto))
				.RowSpacing(12)
				.Padding(16)
				.Children(
					new Label()
						.Row(Row.Header).Column(0)
						.Text("The badge on this tab counts the unread messages. Mark them as read to remove it."),

					new CollectionView()
						.Row(Row.Messages).Column(0)
						.ItemTemplate(static () => new Label()
							.Padding(0, 8)
							.Bind(Label.TextProperty, static (string message) => message))
						.Bind(ItemsView.ItemsSourceProperty, static (InboxViewModel vm) => vm.Messages, mode: BindingMode.OneTime),

					new Button()
						.Row(Row.MarkAllAsRead).Column(0)
						.Text("Mark all as read")
						.Style(AppStyles.ButtonStyle)
						.BindCommand(static (InboxViewModel vm) => vm.MarkAllAsReadCommand, mode: BindingMode.OneTime),

					new Button()
						.Row(Row.Search).Column(0)
						.Text("Search messages")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(showSearch)));
	}

	enum Row { Header, Messages, MarkAllAsRead, Search }
}