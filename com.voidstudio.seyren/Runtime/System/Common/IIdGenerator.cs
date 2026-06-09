namespace Seyren.System.Common
{
    /// <summary>
    /// Defines an interface for generating unique identifiers of a specific type.
    /// Implementations should provide sequential or distributed ID generation strategies.
    /// </summary>
    /// <typeparam name="T">The type of entity for which IDs are generated.</typeparam>
    public interface IIdGenerator<T> where T : class
    {
        /// <summary>
        /// Generates and returns the next unique identifier for entities of type T.
        /// </summary>
        /// <returns>The next unique identifier.</returns>
        int GetNextId();

        /// <summary>
        /// Resets the ID generator to its initial state.
        /// Useful for clearing IDs in test scenarios or when restarting a system.
        /// </summary>
        void ResetGenerator();
    }
}
