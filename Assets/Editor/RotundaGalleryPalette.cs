using UnityEngine;

public static partial class RotundaAuthor
{
    private const float GalleryNeutralFill = .53f;
    private static Color GalleryAmbient => Hex("C2BCB2");
    private static Color GalleryBackground => Hex("363330");

    private static readonly string[] GalleryBookColors =
    {
        "5C554E", "534843", "74644F", "554B48", "4C5348", "69594C", "61564E"
    };

    private static void ApplyGalleryMaterial(Material material, string sourceName)
    {
        // Use the rotunda’s ivory stone and nickel with lighter, less saturated wall and shelf finishes.
        string color = sourceName switch
        {
            "Moss plaster 0" => "BDB8AE",
            "Moss plaster 1" => "C2BDB3",
            "Moss plaster 2" => "B8B3A9",
            "Moss plaster 3" => "C0BCB1",
            "Olive floor" => "CFC2A8",
            "Dark olive shelving" => "6C6156",
            "Olive shelf fronts" => "867D71",
            "Peach arch" => "BBC3C8",
            "Apricot bands" => "C4B496",
            "Incised ornament" => "9F8F77",
            "Frame 1" => "8E8173",
            "Paper spine bands" => "908374",
            "Ivory light strip" => "EFE7D6",
            _ => null
        };
        if (sourceName.StartsWith("Book ", System.StringComparison.Ordinal) &&
            int.TryParse(sourceName.Substring(5), out int book) && book >= 0 && book < GalleryBookColors.Length)
        {
            color = GalleryBookColors[book];
        }
        if (color != null)
            material.SetColor("_Color", Hex(color));

        material.SetFloat("_InteriorFill", GalleryNeutralFill);
        material.SetFloat("_PracticalFill", 0);
        material.SetFloat("_Surface", sourceName switch
        {
            "Peach arch" => .35f,
            "Apricot bands" => .52f,
            "Incised ornament" => .28f,
            _ => 0
        });
        if (sourceName == "Ivory light strip")
            material.SetVector("_EmissionColor", new Vector4(.24f, .18f, .105f, 1));
        else if (sourceName == "Apricot bands")
            material.SetVector("_EmissionColor", new Vector4(.045f, .026f, .011f, 1));
    }

    private static void ApplyGalleryLighting(Light key, Light practical)
    {
        if (key != null)
        {
            key.color = Hex("FFF5E7");
            key.intensity = .96f;
        }
        if (practical != null)
        {
            practical.color = Hex("FFE6C1");
            practical.intensity = .44f;
        }
    }
}
