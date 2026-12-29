namespace PatchPanda.Web.Helpers;

/// <summary>
/// Per-container switch for automatic updates. It is stored as a setting under the container's name rather than on the
/// container row, because rows are deleted and re-created when a stack is taken down, which would silently turn
/// automatic updates back on.
/// </summary>
public static class AutoUpdateHelper
{
    public static string GetDisabledKey(string containerName) =>
        Constants.SettingsKeys.AUTO_UPDATE_DISABLED_PREFIX + containerName;

    public static bool IsAutoUpdateDisabled(
        this Container container,
        IReadOnlyDictionary<string, string> settings
    ) =>
        settings.TryGetValue(GetDisabledKey(container.Name), out var value)
        && bool.TryParse(value, out var disabled)
        && disabled;

    /// <summary>
    /// Finds the container that keeps <paramref name="container"/> from being updated automatically: itself, or one in
    /// the same stack that would be updated along with it.
    /// </summary>
    public static Container? FindAutoUpdateBlocker(
        this Container container,
        IReadOnlyCollection<Container> disabledContainers
    ) =>
        disabledContainers.FirstOrDefault(x => x.Id == container.Id)
        ?? disabledContainers.FirstOrDefault(x =>
            x.StackId == container.StackId
            && (
                x.TargetImage == container.TargetImage
                || (
                    !x.IsSecondary
                    && x.MultiContainerAppId is not null
                    && x.MultiContainerAppId == container.MultiContainerAppId
                )
            )
        );

    public static async Task SetAutoUpdateDisabled(
        DataContext db,
        string containerName,
        bool disabled,
        CancellationToken cancellationToken = default
    )
    {
        var key = GetDisabledKey(containerName);
        var existing = await db.AppSettings.FindAsync([key], cancellationToken);

        if (disabled && existing is null)
            db.AppSettings.Add(new() { Key = key, Value = bool.TrueString });
        else if (disabled)
            existing!.Value = bool.TrueString;
        else if (existing is not null)
            db.AppSettings.Remove(existing);

        await db.SaveChangesAsync(cancellationToken);
    }
}
