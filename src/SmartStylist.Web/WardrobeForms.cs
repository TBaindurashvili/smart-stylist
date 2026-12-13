using Microsoft.AspNetCore.Mvc;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Web;

/// <summary>
/// My wardrobe's two plain HTML forms (add, remove). Each saves, then sends the browser back to the page, so the page
/// needs no live connection or JavaScript and a refresh never adds the same thing twice. Antiforgery is checked by
/// <c>UseAntiforgery</c>; the page puts the token in each form.
/// </summary>
public static class WardrobeForms
{
    public static void MapWardrobeForms(this WebApplication app)
    {
        app.MapPost("/wardrobe/add", async ([FromForm] long person, [FromForm] string? slot, [FromForm] string? colour, [FromForm] string? name,
            [FromForm] string? brand, StyleProfiles profiles, OwnedItems owned, CancellationToken cancellationToken) =>
        {
            if (Capsule.Find(slot ?? "") is null || await profiles.GetAsync(person, cancellationToken) is null)
            {
                return Back(person, null);
            }

            await owned.AddAsync(person, slot!, colour, name, brand, cancellationToken);
            return Back(person, "added");
        });

        app.MapPost("/wardrobe/remove", async ([FromForm] long person, [FromForm] long item, OwnedItems owned, CancellationToken cancellationToken) =>
        {
            await owned.RemoveAsync(person, item, cancellationToken);
            return Back(person, "removed");
        });
    }

    /// <summary>A redirect, so the browser comes back with a GET. "Added." lands at the form, so the next piece is one tap away.</summary>
    private static IResult Back(long person, string? done) =>
        Results.Redirect(done switch
        {
            "added" => $"/wardrobe?person={person}&done=added#add",
            "removed" => $"/wardrobe?person={person}&done=removed#own",
            _ => $"/wardrobe?person={person}#add",
        }, permanent: false, preserveMethod: false);
}
