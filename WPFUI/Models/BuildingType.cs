namespace WPFUI.Models
{
    public enum BuildingType
    {
        None,
        
        // Resource Production Buildings
        Farm,           // Food üretimi
        LumberMill,     // Wood üretimi
        CoalMine,       // Coal üretimi
        IronMine,       // Iron üretimi
        
        // Residential
        House,          // Siviller için ev
        
        // Military
        Barracks,       // Asker eğitimi
        
        // Defense
        Wall,           // Savunma duvarı
        DefenseTower    // Savunma kulesi
    }
}
