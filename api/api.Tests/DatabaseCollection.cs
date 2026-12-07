namespace api.Tests;

/// <summary>
/// Tests in this collection share one real database and reset it before each
/// test, so they run one at a time and never alongside other test classes.
/// </summary>
[CollectionDefinition("Database", DisableParallelization = true)]
public class DatabaseCollection;
