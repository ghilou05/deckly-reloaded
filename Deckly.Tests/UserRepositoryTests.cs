using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Models;
using Deckly.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Tests;

public class UserRepositoryTests
{
    private static DecklyDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<DecklyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task GetByUsernameAsync_ReturnsCorrectUser()
    {
        using var ctx = CreateContext();
        ctx.Users.Add(new User { Username = "alice", PasswordHash = "hash1" });
        await ctx.SaveChangesAsync();

        var result = await new UserRepository(ctx).GetByUsernameAsync("alice");

        Assert.NotNull(result);
        Assert.Equal("alice", result.Username);
    }

    [Fact]
    public async Task GetByUsernameAsync_ReturnsNull_WhenUsernameDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new UserRepository(ctx).GetByUsernameAsync("ghost");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectUser()
    {
        using var ctx = CreateContext();
        var user = new User { Username = "bob", PasswordHash = "hash2" };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        var result = await new UserRepository(ctx).GetByIdAsync(user.Id);

        Assert.NotNull(result);
        Assert.Equal("bob", result.Username);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenUserDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new UserRepository(ctx).GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_PersistsUserAndReturnsWithGeneratedId()
    {
        using var ctx = CreateContext();
        var user = new User { Username = "newuser", PasswordHash = "hash3" };

        var result = await new UserRepository(ctx).CreateAsync(user);

        Assert.True(result.Id > 0);
        Assert.Equal(1, await ctx.Users.CountAsync());
    }

    [Fact]
    public async Task UpdateUsernameAsync_UpdatesUsernameCorrectly()
    {
        using var ctx = CreateContext();
        var user = new User { Username = "oldname", PasswordHash = "hash" };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        var result = await new UserRepository(ctx).UpdateUsernameAsync(user.Id, "newname");

        Assert.NotNull(result);
        Assert.Equal("newname", result.Username);
        Assert.Equal("newname", (await ctx.Users.FindAsync(user.Id))!.Username);
    }

    [Fact]
    public async Task UpdateUsernameAsync_ReturnsNull_WhenUserDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new UserRepository(ctx).UpdateUsernameAsync(999, "newname");

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdatePasswordAsync_UpdatesPasswordHashCorrectly()
    {
        using var ctx = CreateContext();
        var user = new User { Username = "user", PasswordHash = "oldhash" };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        var result = await new UserRepository(ctx).UpdatePasswordAsync(user.Id, "newhash");

        Assert.NotNull(result);
        Assert.Equal("newhash", result.PasswordHash);
        Assert.Equal("newhash", (await ctx.Users.FindAsync(user.Id))!.PasswordHash);
    }

    [Fact]
    public async Task UpdatePasswordAsync_ReturnsNull_WhenUserDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new UserRepository(ctx).UpdatePasswordAsync(999, "newhash");

        Assert.Null(result);
    }
}
