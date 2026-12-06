namespace Doka.EntityFrameworkCore.MySql;

internal sealed record MySqlScaffoldingState(
    string? DetectedServerVersionText,
    bool UsesNetTopologySuiteScaffolding
);
