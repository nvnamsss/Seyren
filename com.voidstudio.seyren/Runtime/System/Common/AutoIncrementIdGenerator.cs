namespace Seyren.System.Common
{
    /// <summary>
    /// A thread-safe auto-increment ID generator that produces sequential integers starting from 1.
    /// Each type T maintains its own independent counter, enabling per-type ID isolation.
    /// </summary>
    /// <typeparam name="T">The entity type for which IDs are generated.</typeparam>
    public class AutoIncrementIdGenerator<T> : IIdGenerator<T> where T : class
    {
        private int _nextId = 1;
        private readonly object _lock = new object();

        /// <summary>
        /// Generates and returns the next sequential ID, starting from 1.
        /// Thread-safe via lock.
        /// </summary>
        /// <returns>The next sequential ID (1, 2, 3, ...).</returns>
        public int GetNextId()
        {
            lock (_lock)
            {
                return _nextId++;
            }
        }

        /// <summary>
        /// Resets the ID counter back to 1.
        /// Useful for clearing IDs in test scenarios or system resets.
        /// </summary>
        public void ResetGenerator()
        {
            lock (_lock)
            {
                _nextId = 1;
            }
        }
    }
}
