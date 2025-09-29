using Microsoft.Extensions.DependencyInjection;
using Nextcloud.Interfaces;
using Nextcloud.Models.Provisioning;
using Xunit.Priority;

namespace Nextcloud.Tests;


[TestCaseOrderer(PriorityOrderer.Name, PriorityOrderer.Assembly)]
public class ProvisioningTests : TestBase
{
    private readonly INextcloudProvisioningClient client;
    private readonly string testGroup;
    private readonly CreateUserRequest testUserProps;

    public ProvisioningTests(NextcloudContainer nextcloud) : base(nextcloud)
    {
        client = ServiceProvider.GetRequiredService<INextcloudProvisioningClient>();

        testGroup = "testGroup";
        testUserProps = new CreateUserRequest
        {
            UserId = "test",
            DisplayName = "DisplayName",
            Email = "test@example.org",
            Groups = ["admin"],
            Subadmin = [testGroup],
            Manager = "admin",
            Language = "en",
            Password = "testPasswort!123",
            Quota = "1 GB"
        };
    }

    [Fact, Priority(0)]
    public async void GetUsersReturnsAdmin()
    {
        var users = await client.GetUsers();
        
        Assert.Single(users, u => u.Id == "admin");
    }

    [Fact, Priority(0)]
    public async void GetGroupsReturnsAdmin()
    {
        var groups = await client.GetGroups();

        Assert.Single(groups, g => g.Id == "admin");
    }

    [Fact, Priority(1)]
    public async void CreateGroupReturnsCorrectGroupId()
    {
        await client.CreateGroup(testGroup, testGroup);
        var groups = await client.GetGroups();

        Assert.Equal(2, groups.Count());
        Assert.Contains(groups, g => g.Id == testGroup);
    }

    [Fact, Priority(2)]
    public async void CreateUserReturnsCorrectUserId()
    {
        var userId = await client.CreateUser(testUserProps);
        Assert.NotNull(userId);
        Assert.Equal(testUserProps.UserId, userId);

        var users = await client.GetUsers();
        Assert.Equal(2, users.Count());
        Assert.Contains(users, u => u.Id == testUserProps.UserId);

        var user = users.First(u => u.Id == testUserProps.UserId);
        Assert.Equal(testUserProps.DisplayName, user.DisplayName);
        Assert.Equal(testUserProps.Email, user.Email);
        Assert.Equal(testUserProps.Groups, user.Groups);
        Assert.Equal(testUserProps.Subadmin, user.Subadmin);
        Assert.Equal(testUserProps.Manager, user.Manager);
        Assert.Equal(testUserProps.Language, user.Language);
        Assert.Equal(1_073_741_824, user.Quota.Quota);
    }

    [Fact, Priority(3)]
    public async void EditUserChangesValues()
    {
        await client.EditUser(testUserProps.UserId, new EditUserRequest()
        {
            DisplayName = "test2",
            Email = "test2@example.org",
            Quota = "2 GB",
            Phone = "123456789",
            Address = "test street 1",
            Website = "https://example.org",
            Twitter = "@test"
        });

        var users = await client.GetUsers();
        Assert.Equal(2, users.Count());
        Assert.Contains(users, u => u.Id == testUserProps.UserId);

        var user = users.First(u => u.Id == testUserProps.UserId);
        Assert.Equal("test2", user.DisplayName);
        Assert.Equal("test2@example.org", user.Email);
        Assert.Equal(2147483648, user.Quota.Quota);
    }

    [Fact, Priority(3)]
    public async void EditGroupChangesValues()
    {
        await client.EditGroup(testGroup, "testGroup2");

        var groups = await client.GetGroups();
        Assert.Equal(2, groups.Count());
        Assert.Contains(groups, g => g.Id == testGroup);

        var group = groups.First(g => g.Id == testGroup);
        Assert.Equal("testGroup2", group.DisplayName);
    }

    [Fact, Priority(4)]
    public async void AddUserToGroupAddsUser()
    {
        await client.AddUserToGroup(testUserProps.UserId, testGroup);


        var users = await client.GetMembers(testGroup);
        Assert.Single( users, u => u == testUserProps.UserId);
    }

    [Fact, Priority(5)]
    public async void RemoveUserFromGroupRemovesUser()
    {
        await client.RemoveUserFromGroup(testUserProps.UserId, testGroup);


        var users = await client.GetMembers(testGroup);
        Assert.Empty(users);
    }

    [Fact, Priority(6)]
    public async void DeleteUserRemovesUser()
    {
        await client.DeleteUser(testUserProps.UserId);


        var users = await client.GetUsers();
        Assert.Single(users, u => u.Id != testUserProps.UserId);
    }

    [Fact, Priority(6)]
    public async void DeleteGroupRemovesGroup()
    {
        await client.DeleteGroup(testGroup);


        var groups = await client.GetGroups();
        Assert.Single( groups, g => g.Id != testGroup);
    }
}