using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Design;

[assembly: DesignTimeServicesReference(
    "Doka.EntityFrameworkCore.MySql.MySqlNetTopologySuiteDesignTimeServices, Doka.EntityFrameworkCore.MySql.NetTopologySuite",
    "Doka.EntityFrameworkCore.MySql"
)]
[assembly: InternalsVisibleTo("Doka.EntityFrameworkCore.MySql.Tests")]
[assembly: InternalsVisibleTo("Doka.EntityFrameworkCore.MySql.Functional.Tests")]
[assembly: InternalsVisibleTo("Doka.EntityFrameworkCore.MySql.Integration.Tests")]
