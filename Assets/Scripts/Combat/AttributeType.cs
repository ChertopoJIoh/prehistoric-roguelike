namespace PrehistoricRoguelike.Combat
{
    /// <summary>Атрибуты персонажа.</summary>
    public enum AttributeType
    {
        /// <summary>Сила: урон тяжелого оружия и максимальное здоровье.</summary>
        Strength,
        /// <summary>Ловкость: урон быстрого оружия, скорость атаки, дальность переката.</summary>
        Agility,
        /// <summary>Интеллект: урон способностей и скорость их перезарядки.</summary>
        Intelligence
    }

    /// <summary>Названия и описания атрибутов для интерфейса.</summary>
    public static class AttributeInfo
    {
        /// <summary>Название атрибута на русском.</summary>
        public static string Name(AttributeType type) => type switch
        {
            AttributeType.Strength => "Сила",
            AttributeType.Agility => "Ловкость",
            _ => "Интеллект"
        };

        /// <summary>Краткое описание эффекта атрибута.</summary>
        public static string Description(AttributeType type) => type switch
        {
            AttributeType.Strength => "+урон тяжелого оружия, +10 к здоровью",
            AttributeType.Agility => "+урон быстрого оружия, +5% скорости атаки, +3% переката",
            _ => "+урон посоха и способностей, быстрее перезарядка"
        };
    }
}
