using Scena.Scenes.Catalog;
using Scena.Scenes.Model;
using Scena.Scenes.Selection;

namespace Scena.Core.Tests.Scenes;

public sealed class SceneSelectionTests
{
    [Fact]
    public async Task SelectChangesTheCurrentSceneOnce()
    {
        Scene scene = new(SceneId.New(), "Development", []);
        SceneSelection selection = new(new InMemorySceneCatalog([scene]));
        int changeCount = 0;
        selection.Changed += (_, _) => changeCount++;

        await selection.SelectAsync(scene.Id);
        await selection.SelectAsync(scene.Id);

        Assert.Same(scene, selection.Current);
        Assert.Equal(1, changeCount);
    }

    [Fact]
    public async Task SelectRejectsAnUnknownScene()
    {
        SceneSelection selection = new(new InMemorySceneCatalog([]));

        await Assert.ThrowsAsync<KeyNotFoundException>(async () => await selection.SelectAsync(SceneId.New()));
    }
}

