namespace PrehistoricRoguelike.Combat
{
    /// <summary>Источник значений атрибутов (персонаж, тестовые данные).</summary>
    public interface IAttributeSource
    {
        /// <summary>Возвращает значение атрибута.</summary>
        int Get(AttributeType type);
    }
}
