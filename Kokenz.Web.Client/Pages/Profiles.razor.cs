using Kokenz.Shared.Pages;

namespace Kokenz.Web.Client.Pages;

public partial class Profiles
{
    private static readonly string[] WebAvatarPool =
    [
        "_content/Kokenz.Shared/img/assets/avatars/avatar-blue-cheer.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-purple-idea.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-green-bubbles.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-blue-jump.png"
    ];

    protected override string[] AvatarPool => WebAvatarPool;
}
