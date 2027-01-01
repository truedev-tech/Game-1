using Godot;                                                    // Доступ к Resource, [GlobalClass], [Export], Mathf

public enum Race                                                  // Расы — дают статичные значения по уровню
{
    Human,                                                        // Человек
    Demon,                                                        // Демон
    CrystalSecondGen,                                             // Кристаллиец (Второго поколения)
    Monster,                                                      // Монстр
    HalfDemon                                                     // Полу-Демон (Полу-человек)
}

public enum CharClass                                             // Классы — дают множители по рангу
{
    Fighter,                                                      // Боец
    DemonServant,                                                 // Демонический слуга
    CrystalFirstGen,                                              // Кристаллиец (Первого поколения)
    FistFighter,                                                  // Фихтовальщик
    Paladin                                                       // Паладин
}

public enum EnemyTier                                             // Тир врага — задаёт множители для TTK-разрыва
{
    None,                                                         // Не враг (игрок/сопартиец) — множители не применяются
    Base,                                                         // Простой враг — TTK-разрыв 2.5 (для партии из 2)
    Elite,                                                        // Элитный враг — TTK-разрыв 5
    Boss                                                          // Босс — TTK-разрыв 10
}

[GlobalClass]                                                    // Регистрирует как глобальный тип — можно создавать .tres
public partial class CharacterStats : Resource                   // Описание характеристик любого персонажа; partial обязателен
{                                                                // Открываем тело класса

    // ── Идентификация ───────────────────────────────────────────
    [Export] public Race race = Race.Human;                      // Раса — определяет статы от уровня
    [Export] public CharClass charClass = CharClass.Fighter;    // Класс — определяет множители от ранга
    [Export(PropertyHint.Range, "1,100")] public int level = 1; // Уровень (1–100)
    [Export] public string rank = "E";                          // Ранг: "E", "D", "C", "B", "A", "S"
    [Export] public EnemyTier enemy_tier = EnemyTier.None;      // Тир врага: None (игрок/сопартиец), Base, Elite, Boss

    // ── Базовая скорость ────────────────────────────────────────
    [Export] public float base_speed = 5.0f;                     // Скорость движения до модификаторов от ранга
    [Export] public float spint_coeffidient;                    // Экспортируемая переменная: множитель скорости бега (Sprint); опечатка «spint_coeffidient» сохранена из оригинального GDScript, чтобы не ломать совместимость
    [Export] public float dodge_magnitude;                      // Экспортируемая переменная: величина/дистанция кувырка (dodge); в текущем коде напрямую не используется, но заложена под будущую механику
    public float gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle(); // Читаем настройку гравитации из Project Settings и приводим к float; не [Export], т.к. значение берётся из настроек проекта, а не задаётся вручную в .tres
    [Export] public float custom_blend;                         // Экспортируемая переменная: коэффициент сглаживания (blend) при переключении анимаций; доступна для редактирования в .tres-файле

    // ── Итоговые (вычисляемые) значения ─────────────────────────
    public float MaxHP { get; private set; }                    // Максимум HP
    public float MaxStamina { get; private set; }               // Максимум выносливости
    public float PhysicalDefense { get; private set; }          // Физическая защита
    public float PhysicalDamage { get; private set; }           // Физический урон
    public float MagicDamage { get; private set; }              // Магический урон
    public float DemonDamage { get; private set; }              // Демонический урон
    public float MagicResist { get; private set; }              // Магическое сопротивление
    public float DemonResist { get; private set; }              // Демоническое сопротивление
    public float Speed { get; private set; }                    // Итоговая скорость

    // ── Индексы для таблиц ──────────────────────────────────────
    private int LevelIndex => Mathf.Clamp(level / 10, 0, 10);   // 0=1-9, 1=10-19, ..., 10=100
    private int RankIndex => rank switch                        // Ранг → индекс столбца (E=0..S=5)
    {
        "E" => 0,
        "D" => 1,
        "C" => 2,
        "B" => 3,
        "A" => 4,
        "S" => 5,
        _ => 0
    };

    // ── ТАБЛИЦЫ РАС (статичные значения по уровню) ──────────────
    private static readonly float[,] RACE_HP =
    {
        { 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000, 1100 },       // Human
        { 300, 600, 900, 1200, 1500, 1800, 2100, 2400, 2700, 3000, 3300 }, // Demon
        { 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000, 1100 },       // CrystalSecondGen
        { 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000, 1100 },       // Monster
        { 200, 400, 600, 800, 1000, 1200, 1400, 1600, 1800, 2000, 2200 }   // HalfDemon
    };

    private static readonly float[,] RACE_STAMINA =
    {
        { 100, 250, 400, 550, 700, 850, 1000, 1150, 1300, 1450, 1600 },    // Human
        { 100, 250, 400, 550, 700, 850, 1000, 1150, 1300, 1450, 1600 },    // Demon
        { 100, 250, 400, 550, 700, 850, 1000, 1150, 1300, 1450, 1600 },    // CrystalSecondGen
        { 400, 875, 1350, 1825, 2300, 2775, 3250, 3725, 4200, 4675, 5150 },// Monster
        { 100, 250, 400, 550, 700, 850, 1000, 1150, 1300, 1450, 1600 }     // HalfDemon
    };

    private static readonly float[,] RACE_PHYSICAL_DEF =
    {
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 },                    // Human
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Demon
        { 400, 400, 400, 400, 400, 400, 400, 400, 400, 400, 400 },         // CrystalSecondGen
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 },                    // Monster
        { 45, 45, 45, 45, 45, 45, 45, 45, 45, 45, 45 }                     // HalfDemon
    };

    private static readonly float[,] RACE_PHYSICAL_DMG =
    {
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 },                    // Human
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Demon
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 },                    // CrystalSecondGen
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 },                    // Monster
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 }                     // HalfDemon
    };

    private static readonly float[,] RACE_MAGIC_RESIST =
    {
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Human
        { 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25 },                    // Demon
        { 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100 },         // CrystalSecondGen
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Monster
        { 38, 38, 38, 38, 38, 38, 38, 38, 38, 38, 38 }                     // HalfDemon
    };

    private static readonly float[,] RACE_DEMON_RESIST =
    {
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Human
        { 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100 },         // Demon
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // CrystalSecondGen
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Monster
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 }                     // HalfDemon
    };

    private static readonly float[,] RACE_MAGIC_DMG =
    {
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Human
        { 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25 },                    // Demon
        { 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100 },         // CrystalSecondGen
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Monster
        { 38, 38, 38, 38, 38, 38, 38, 38, 38, 38, 38 }                     // HalfDemon
    };

    private static readonly float[,] RACE_DEMON_DMG =
    {
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Human
        { 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100 },         // Demon
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // CrystalSecondGen
        { 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50 },                    // Monster
        { 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75 }                     // HalfDemon
    };

    // ── ТАБЛИЦЫ КЛАССОВ (множители по рангу E–S) ────────────────
    private static readonly float[,] CLASS_HP_MULT =
    {
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // Fighter
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // DemonServant
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // CrystalFirstGen
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // FistFighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f }                             // Paladin
    };

    private static readonly float[,] CLASS_STAMINA_MULT =
    {
        { 1.0f, 1.5f, 1.0f, 2.0f, 1.0f, 3.0f },                            // Fighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // DemonServant
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // CrystalFirstGen
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // FistFighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f }                             // Paladin
    };

    private static readonly float[,] CLASS_PHYSICAL_DEF_MULT =
    {
        { 1.0f, 1.5f, 1.0f, 2.0f, 1.0f, 3.0f },                            // Fighter
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // DemonServant
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // CrystalFirstGen
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f },                            // FistFighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f }                             // Paladin
    };

    private static readonly float[,] CLASS_PHYSICAL_DMG_MULT =
    {
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // Fighter
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // DemonServant
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // CrystalFirstGen
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // FistFighter
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f }                             // Paladin
    };

    private static readonly float[,] CLASS_MAGIC_RESIST_MULT =
    {
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // Fighter
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f },                            // DemonServant
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // CrystalFirstGen
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f },                            // FistFighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f }                             // Paladin
    };

    private static readonly float[,] CLASS_DEMON_RESIST_MULT =
    {
        { 1.0f, 1.25f, 1.0f, 1.5f, 1.0f, 1.5f },                           // Fighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // DemonServant
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f },                            // CrystalFirstGen
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f },                            // FistFighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f }                             // Paladin
    };

    private static readonly float[,] CLASS_MAGIC_DMG_MULT =
    {
        { 1.0f, 1.5f, 1.0f, 1.5f, 1.0f, 2.0f },                            // Fighter
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f },                            // DemonServant
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // CrystalFirstGen
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // FistFighter
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f }                             // Paladin
    };

    private static readonly float[,] CLASS_DEMON_DMG_MULT =
    {
        { 1.0f, 1.5f, 1.0f, 1.5f, 1.0f, 2.0f },                            // Fighter
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // DemonServant
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f },                            // CrystalFirstGen
        { 1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 4.0f },                            // FistFighter
        { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f }                             // Paladin
    };

    // ── ПЕРЕСЧЁТ ИТОГОВЫХ СТАТОВ ────────────────────────────────
    public void Recalculate()                                    // Пересчитать все итоговые характеристики
    {                                                            // Открываем тело метода Recalculate
        int r = (int)race;                                       // Индекс расы (0..4)
        int c = (int)charClass;                                  // Индекс класса (0..4)
        int l = LevelIndex;                                      // Индекс уровня (0..10)
        int k = RankIndex;                                       // Индекс ранга (0..5)

        MaxHP = RACE_HP[r, l] * CLASS_HP_MULT[c, k];            // HP = раса × класс
        MaxStamina = RACE_STAMINA[r, l] * CLASS_STAMINA_MULT[c, k];       // Выносливость = раса × класс
        PhysicalDefense = RACE_PHYSICAL_DEF[r, l] * CLASS_PHYSICAL_DEF_MULT[c, k];  // Физзащита = раса × класс
        PhysicalDamage = RACE_PHYSICAL_DMG[r, l] * CLASS_PHYSICAL_DMG_MULT[c, k];  // Физурон = раса × класс
        MagicResist = RACE_MAGIC_RESIST[r, l] * CLASS_MAGIC_RESIST_MULT[c, k];  // Маг. сопротивление = раса × класс
        DemonResist = RACE_DEMON_RESIST[r, l] * CLASS_DEMON_RESIST_MULT[c, k];  // Дем. сопротивление = раса × класс
        MagicDamage = RACE_MAGIC_DMG[r, l] * CLASS_MAGIC_DMG_MULT[c, k];     // Маг. урон = раса × класс
        DemonDamage = RACE_DEMON_DMG[r, l] * CLASS_DEMON_DMG_MULT[c, k];     // Дем. урон = раса × класс

        Speed = base_speed * (1.0f + k * 0.05f);                 // Скорость: базовая × (1 + 5% за каждый ранг)

        // ── МНОЖИТЕЛИ ТИРА ВРАГА (TTK-разрыв) ───────────────────
        // Расчёт: при партии из 2 бойцов одинакового тира H_party × D_party = 4 × H × D.
        // Для TTK = 2.5 / 5 / 10 нужен tier_hp × tier_dmg = 10 / 20 / 40.
        if (enemy_tier != EnemyTier.None)                        // Если это враг (не игрок/сопартиец)
        {                                                        // Открываем блок if
            float hp_mult = enemy_tier switch                    // Множитель HP по тиру
            {
                EnemyTier.Base => 5.0f,                         // 5 × 2 = 10 → TTK 2.5
                EnemyTier.Elite => 8.0f,                         // 8 × 2.5 = 20 → TTK 5
                EnemyTier.Boss => 10.0f,                        // 10 × 4 = 40 → TTK 10
                _ => 1.0f
            };

            float dmg_mult = enemy_tier switch                   // Множитель урона по тиру
            {
                EnemyTier.Base => 2.0f,                         // 5 × 2 = 10 → TTK 2.5
                EnemyTier.Elite => 2.5f,                         // 8 × 2.5 = 20 → TTK 5
                EnemyTier.Boss => 4.0f,                         // 10 × 4 = 40 → TTK 10
                _ => 1.0f
            };

            MaxHP *= hp_mult;                           // Масштабируем HP по тиру
            PhysicalDamage *= dmg_mult;                          // Масштабируем физ. урон по тиру
            MagicDamage *= dmg_mult;                          // Маг. урон тоже масштабируем (для будущих врагов-магов)
            DemonDamage *= dmg_mult;                          // Дем. урон тоже масштабируем
            // PhysicalDefense не масштабируем — иначе TTK-разрыв нарушится
        }                                                        // Закрываем блок if
    }                                                            // Закрываем тело метода Recalculate

    // ── ХЕЛПЕРЫ ─────────────────────────────────────────────────
    public float GetElementalResist(string element, bool isDemonElement = false) // Сопротивление стихии по типу
    {
        return isDemonElement ? DemonResist : MagicResist;       // Демоническая → DemonResist, магическая → MagicResist
    }

    public float GetElementalDamage(string element, bool isDemonElement = false) // Урон стихии по типу
    {
        return isDemonElement ? DemonDamage : MagicDamage;       // Демоническая → DemonDamage, магическая → MagicDamage
    }

}                                                                // Закрываем тело класса CharacterStats