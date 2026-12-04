namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Tpt_mapping_roundtrips_on_mysql84() => VerifyMappingRoundtripAsync<TptLeaf>(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Tpt_mapping_roundtrips_on_mysql97() => VerifyMappingRoundtripAsync<TptLeaf>(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Tpt_mapping_roundtrips_on_mariadb1011() => VerifyMappingRoundtripAsync<TptLeaf>(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Tpt_mapping_roundtrips_on_mariadb114() => VerifyMappingRoundtripAsync<TptLeaf>(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Tpt_mapping_roundtrips_on_mariadb118() => VerifyMappingRoundtripAsync<TptLeaf>(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Tpt_mapping_roundtrips_on_mariadb123() => VerifyMappingRoundtripAsync<TptLeaf>(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Tpc_mapping_roundtrips_on_mysql84() => VerifyMappingRoundtripAsync<TpcRoot>(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Tpc_mapping_roundtrips_on_mysql97() => VerifyMappingRoundtripAsync<TpcRoot>(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Tpc_mapping_roundtrips_on_mariadb1011() => VerifyMappingRoundtripAsync<TpcRoot>(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Tpc_mapping_roundtrips_on_mariadb114() => VerifyMappingRoundtripAsync<TpcRoot>(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Tpc_mapping_roundtrips_on_mariadb118() => VerifyMappingRoundtripAsync<TpcRoot>(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Tpc_mapping_roundtrips_on_mariadb123() => VerifyMappingRoundtripAsync<TpcRoot>(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Entity_split_mapping_roundtrips_on_mysql84() => VerifyMappingRoundtripAsync<SplitMappedItem>(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Entity_split_mapping_roundtrips_on_mysql97() => VerifyMappingRoundtripAsync<SplitMappedItem>(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Entity_split_mapping_roundtrips_on_mariadb1011() => VerifyMappingRoundtripAsync<SplitMappedItem>(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Entity_split_mapping_roundtrips_on_mariadb114() => VerifyMappingRoundtripAsync<SplitMappedItem>(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Entity_split_mapping_roundtrips_on_mariadb118() => VerifyMappingRoundtripAsync<SplitMappedItem>(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Entity_split_mapping_roundtrips_on_mariadb123() => VerifyMappingRoundtripAsync<SplitMappedItem>(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Table_split_mapping_roundtrips_on_mysql84() => VerifyMappingRoundtripAsync<SharedMappedDetail>(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Table_split_mapping_roundtrips_on_mysql97() => VerifyMappingRoundtripAsync<SharedMappedDetail>(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Table_split_mapping_roundtrips_on_mariadb1011() => VerifyMappingRoundtripAsync<SharedMappedDetail>(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Table_split_mapping_roundtrips_on_mariadb114() => VerifyMappingRoundtripAsync<SharedMappedDetail>(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Table_split_mapping_roundtrips_on_mariadb118() => VerifyMappingRoundtripAsync<SharedMappedDetail>(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Table_split_mapping_roundtrips_on_mariadb123() => VerifyMappingRoundtripAsync<SharedMappedDetail>(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Owned_reference_mapping_roundtrips_on_mysql84() => VerifyMappingRoundtripAsync<OwnedMappedItem>(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Owned_reference_mapping_roundtrips_on_mysql97() => VerifyMappingRoundtripAsync<OwnedMappedItem>(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Owned_reference_mapping_roundtrips_on_mariadb1011() => VerifyMappingRoundtripAsync<OwnedMappedItem>(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Owned_reference_mapping_roundtrips_on_mariadb114() => VerifyMappingRoundtripAsync<OwnedMappedItem>(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Owned_reference_mapping_roundtrips_on_mariadb118() => VerifyMappingRoundtripAsync<OwnedMappedItem>(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Owned_reference_mapping_roundtrips_on_mariadb123() => VerifyMappingRoundtripAsync<OwnedMappedItem>(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Shadow_composite_mapping_roundtrips_on_mysql84() => VerifyMappingRoundtripAsync<ShadowMappedItem>(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Shadow_composite_mapping_roundtrips_on_mysql97() => VerifyMappingRoundtripAsync<ShadowMappedItem>(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Shadow_composite_mapping_roundtrips_on_mariadb1011() => VerifyMappingRoundtripAsync<ShadowMappedItem>(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Shadow_composite_mapping_roundtrips_on_mariadb114() => VerifyMappingRoundtripAsync<ShadowMappedItem>(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Shadow_composite_mapping_roundtrips_on_mariadb118() => VerifyMappingRoundtripAsync<ShadowMappedItem>(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Shadow_composite_mapping_roundtrips_on_mariadb123() => VerifyMappingRoundtripAsync<ShadowMappedItem>(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);
}
