using Xunit;

// The process catalogue is one shared isolated database. Host tests must not overlap catalogue writes.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
