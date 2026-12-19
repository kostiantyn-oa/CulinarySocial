namespace CulinarySocial.Domain.Dictionaries;

/// <summary>
/// Група одиниць. Конвертуються лише одиниці маси (г ↔ кг) та об'єму (мл ↔ л ↔ ст. л.).
/// «Штуки» та «інше» (щіпка, пучок, зубчик) сумуються лише з тією самою одиницею.
/// </summary>
public enum UnitGroup
{
    Mass,
    Volume,
    Piece,
    Other,
}
