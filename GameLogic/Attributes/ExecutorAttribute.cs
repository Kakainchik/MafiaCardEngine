namespace GameLogic.Attributes
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class ExecutorAttribute : Attribute
    {
        private readonly ExecutorType executorType;

        public ExecutorType EType => executorType;

        public int NumberAbilities { get; set; } = 1;

        public ExecutorAttribute(ExecutorType executorType)
        {
            this.executorType = executorType;

            if(this.executorType == ExecutorType.NONE)
            {
                NumberAbilities = 0;
            }
        }
    }

    public enum ExecutorType
    {
        /// <summary>
        /// Cannot target anyone.
        /// </summary>
        NONE,
        /// <summary>
        /// Can target one player except oneself.
        /// </summary>
        TARGET,
        /// <summary>
        /// Can target two players except oneself. The targets cannot be the same.
        /// </summary>
        TARGET_TARGET,
        /// <summary>
        /// The first target cannot be oneself. The second target is anyone.
        /// </summary>
        TARGET_ANYTARGET
    }
}
