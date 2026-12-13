using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>همکار فقط بخش‌هایی را در منو می‌بیند که دسترسی دارد؛ همکاران فقط برای مدیر کل است.</summary>
public class AdminMenuCatalogTests
{
    private static string[] Visible(bool superAdmin, params string[] granted)
        => AdminMenuCatalog.VisibleFor(superAdmin, granted).Select(i => i.Id).ToArray();

    [Fact]
    public void SuperAdmin_SeesEverything()
    {
        Assert.Equal(new[] { "home", "dashboard", "content", "taxonomy", "staff", "users", "comments", "requests", "layout", "settings" }, Visible(true));
    }

    [Fact]
    public void Staff_WithoutKeys_SeesOnlyHome()
    {
        Assert.Equal(new[] { "home" }, Visible(false));
    }

    [Fact]
    public void Staff_SeesOnlyGrantedSections()
    {
        Assert.Equal(new[] { "home", "users" }, Visible(false, PermissionKeys.Users));
        Assert.Equal(new[] { "home", "settings" }, Visible(false, PermissionKeys.Settings));
        Assert.Equal(new[] { "home", "taxonomy" }, Visible(false, PermissionKeys.Taxonomy));
        Assert.Equal(new[] { "home", "content" }, Visible(false, PermissionKeys.Content));
        Assert.Equal(new[] { "home", "content", "taxonomy", "users", "settings" }, Visible(false, PermissionKeys.Users, PermissionKeys.Settings, PermissionKeys.Taxonomy, PermissionKeys.Content));
    }

    [Fact]
    public void CommentsSection_NeedsItsPermission_AndIsTiedToTheCommentsModule()
    {
        Assert.Equal(new[] { "home", "comments" }, Visible(false, PermissionKeys.Comments));

        var item = AdminMenuCatalog.Items.Single(i => i.Id == "comments");
        Assert.Equal(FeatureKeys.Comments, item.FeatureKey);
        Assert.All(AdminMenuCatalog.Items.Where(i => i.Id is not ("comments" or "requests")), other => Assert.Null(other.FeatureKey));
    }

    [Fact]
    public void LayoutSection_NeedsItsPermission_AndPointsToTheAppearanceHub()
    {
        Assert.Equal(new[] { "home", "layout" }, Visible(false, PermissionKeys.Layout));
        Assert.DoesNotContain("layout", Visible(false, PermissionKeys.Content, PermissionKeys.Settings));

        var item = AdminMenuCatalog.Items.Single(i => i.Id == "layout");
        Assert.Equal(PermissionKeys.Layout, item.Permission);
        Assert.Null(item.FeatureKey);
        Assert.Equal("/admin/layout", item.Path);
    }

    [Fact]
    public void RequestsSection_NeedsItsPermission_AndIsTiedToTheContentRequestsModule()
    {
        Assert.Equal(new[] { "home", "requests" }, Visible(false, PermissionKeys.Requests));
        Assert.Equal(new[] { "home" }, Visible(false, PermissionKeys.Comments, PermissionKeys.Content).Where(id => id == "requests" || id == "home").ToArray());

        var item = AdminMenuCatalog.Items.Single(i => i.Id == "requests");
        Assert.Equal(FeatureKeys.ContentRequests, item.FeatureKey);
        Assert.Equal(PermissionKeys.Requests, item.Permission);
        Assert.Equal("/admin/requests", item.Path);
    }

    [Fact]
    public void Staff_NeverSeesStaffManagement_EvenWithEveryKey()
    {
        Assert.DoesNotContain("staff", Visible(false, PermissionKeys.All.ToArray()));
    }

    [Fact]
    public void KeysForSectionsNotBuiltYet_ShowNothingExtra()
    {
        // فقط «پشتیبان‌گیری» (مرحله‌ی ۲۱) هنوز بخشی ندارد
        Assert.Equal(new[] { "home" }, Visible(false, PermissionKeys.Backup));
    }

    [Fact]
    public void DashboardSection_NeedsItsPermission_AndPointsToTheDashboard()
    {
        Assert.Equal(new[] { "home", "dashboard" }, Visible(false, PermissionKeys.Dashboard));
        Assert.DoesNotContain("dashboard", Visible(false, PermissionKeys.Content, PermissionKeys.Settings));

        var item = AdminMenuCatalog.Items.Single(i => i.Id == "dashboard");
        Assert.Equal(PermissionKeys.Dashboard, item.Permission);
        Assert.Null(item.FeatureKey);
        Assert.Equal("/admin/dashboard", item.Path);
    }

    [Fact]
    public void EveryItem_UsesAKnownKey_AndPanelPaths()
    {
        foreach (var item in AdminMenuCatalog.Items)
        {
            Assert.True(item.Permission is null || PermissionRules.IsValidKey(item.Permission));
            Assert.True(AdminAccessRules.IsAdminPath(item.Path));
        }
    }
}
