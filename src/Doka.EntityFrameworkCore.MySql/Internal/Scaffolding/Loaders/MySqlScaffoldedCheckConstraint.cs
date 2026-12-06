namespace Doka.EntityFrameworkCore.MySql;

internal sealed record MySqlScaffoldedCheckConstraint(
    string Name,
    string Sql
);
