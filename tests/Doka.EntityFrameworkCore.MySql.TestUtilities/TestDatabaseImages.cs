namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Reads the pinned multi-platform images of the supported test matrix from the embedded
/// <c>docker/compose.yml</c>, the single place that names them.
/// </summary>
public static class TestDatabaseImages
{
    private const string ResourceName = "Doka.EntityFrameworkCore.MySql.DatabaseImages";

    private static readonly IReadOnlyDictionary<string, string> s_images = ReadCatalog();

    /// <summary>Gets the pinned MySQL 8.4 image.</summary>
    public static string MySql84 => Resolve("mysql84");

    /// <summary>Gets the pinned MySQL 9.7 image.</summary>
    public static string MySql97 => Resolve("mysql97");

    /// <summary>Gets the pinned MariaDB 10.11 image.</summary>
    public static string MariaDb1011 => Resolve("mariadb1011");

    /// <summary>Gets the pinned MariaDB 11.4 image.</summary>
    public static string MariaDb114 => Resolve("mariadb114");

    /// <summary>Gets the pinned MariaDB 11.8 image.</summary>
    public static string MariaDb118 => Resolve("mariadb118");

    /// <summary>Gets the pinned MariaDB 12.3 image.</summary>
    public static string MariaDb123 => Resolve("mariadb123");

    /// <summary>Gets the tag and digest of the image of one Compose service.</summary>
    /// <param name="service">The service name, which is also the test target name.</param>
    /// <returns>The image reference with its tag and SHA-256 digest.</returns>
    /// <exception cref="InvalidOperationException">The Compose file pins no image for the service.</exception>
    public static string Resolve(
        string service
    ) => s_images.TryGetValue(service, out var image)
        ? image
        : throw new InvalidOperationException($"docker/compose.yml pins no image for service '{service}'.");

    /// <summary>Reads the image of each service from the text of the Compose file.</summary>
    /// <remarks>
    /// The reader accepts the form the repository contract enforces: a service is a key indented by two
    /// spaces, and its image is a plain scalar <c>image:</c> entry with a tag and a SHA-256 digest.
    /// </remarks>
    /// <param name="reader">The text of the Compose file.</param>
    /// <returns>The image reference of each service that declares one.</returns>
    /// <exception cref="InvalidOperationException">An image has no digest, or no service declares one.</exception>
    public static IReadOnlyDictionary<string, string> Parse(
        TextReader reader
    )
    {
        ArgumentNullException.ThrowIfNull(reader);
        var images = new Dictionary<string, string>(StringComparer.Ordinal);
        string? service = null;

        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 3
                && line.StartsWith("  ", StringComparison.Ordinal)
                && line[2] is not (' ' or '#')
                && line.EndsWith(':'))
            {
                service = line[2..^1];

                continue;
            }

            var entry = line.TrimStart();
            if (service is null
                || !entry.StartsWith("image:", StringComparison.Ordinal))
            {
                continue;
            }

            var image = entry["image:".Length..]
                .Trim();

            if (!image.Contains("@sha256:", StringComparison.Ordinal)
                || !images.TryAdd(service, image))
            {
                throw new InvalidOperationException(
                    $"docker/compose.yml must pin exactly one image with a SHA-256 digest for service '{service}'.");
            }
        }

        return images.Count == 0
            ? throw new InvalidOperationException("docker/compose.yml pins no database image.")
            : images;
    }

    private static IReadOnlyDictionary<string, string> ReadCatalog()
    {
        using var stream = typeof(TestDatabaseImages).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The embedded Compose file is missing.");

        using var reader = new StreamReader(stream);

        return Parse(reader);
    }
}
