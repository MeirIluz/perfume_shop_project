using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.Services;

namespace PerfumeShop.Controllers;

public class ChatTurn
{
    [Required, RegularExpression("^(user|model)$")] public string Role { get; set; } = "";
    [Required, StringLength(1500)] public string Text { get; set; } = "";
}

public class AskRequest
{
    [Required(ErrorMessage = "Please type a question."), StringLength(500, ErrorMessage = "Please keep the question under 500 characters.")]
    public string Message { get; set; } = "";

    // the last few messages of the chat, so follow-up questions ("and the cheaper one?") make sense
    [MaxLength(8)] public List<ChatTurn> History { get; set; } = new();
}

// The AI perfume assistant. Guests may use it too.
// Browser --(POST JSON)--> this controller --(HTTPS + JSON, key in header)--> Gemini
// Gemini only suggests product ids; every id is checked against the database and the cards show database data.
public class AssistantController : Controller
{
    private readonly ShopDbContext _db;
    private readonly GeminiClient _ai;
    private readonly ILogger<AssistantController> _log;

    public AssistantController(ShopDbContext db, GeminiClient ai, ILogger<AssistantController> log)
    {
        _db = db;
        _ai = ai;
        _log = log;
    }

    // POST /Assistant/Ask   body: {"message":"a fresh summer scent under $150","history":[...]}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask([FromBody] AskRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { error = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage });   // 400

        var now = DateTime.Now;
        // only what a shopper may see: hidden and removed perfumes never reach the AI
        var catalog = await _db.Products.Include(p => p.Category)
            .Where(p => !p.IsHidden && !p.IsDeleted).OrderBy(p => p.Id).ToListAsync(ct);

        var prompt = new StringBuilder("""
            You are the perfume advisor of an online perfume shop. Answer ONLY from the catalog below.
            Rules:
            - Use only facts that appear in the catalog. If something is not written there (e.g. a note, size or longevity that is missing), say the shop doesn't list it. Never invent details.
            - intent "search": the customer describes what they want. Put up to 3 matching product ids in productIds, best first, ONLY products with stock > 0. If nothing fits, productIds = [] and noMatch = true.
            - intent "compare": the customer asks to compare products. Put the compared product ids in productIds and compare them using catalog facts.
            - intent "question": a question about price, stock, notes or features of specific products. Put those product ids in productIds.
            - intent "add_to_cart": the customer asks you to put a perfume in their cart/bag. Put that ONE product id in productIds and the number of bottles in quantity (1 if not said). Only products with stock > 0. In reply, ask them to confirm with the button; never say it was already added (only the customer can add it).
            - intent "recommend": the customer asks for suggestions "for me", based on their taste or past orders (see the line after the catalog).
            - intent "other": anything not about the shop's perfumes. Politely say you can only help with the shop's perfumes; productIds = [].
            - Prices are in US dollars; when a sale price is listed, that is the current price.
            - reply: 1 to 4 short, friendly sentences, no markdown, no lists of ids. Always write the reply in the same language as the customer's last message (e.g. Hebrew question -> Hebrew reply); keep perfume and brand names as they are.
            Catalog (one perfume per line):
            """);
        prompt.AppendLine();
        foreach (var p in catalog)
        {
            var price = p.IsDiscountActive(now) ? $"sale ${p.CurrentPrice(now):0.00} (regular ${p.Price:0.00})" : $"${p.Price:0.00}";
            prompt.AppendLine($"id={p.Id} | {p.Name} | {p.Brand} | category: {p.Category?.Name} | price: {price} | stock: {p.Stock} | accords: {p.Accords} | {p.Description} | {p.Specifications}");
        }

        // personalized recommendations: a signed-in customer's past purchases (cancelled orders don't count)
        var bought = new List<(int Id, string Name)>();
        if (User.IsInRole(Roles.Customer) && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            bought = (await _db.OrderItems
                .Where(i => i.Order!.UserId == userId && i.Order.Status != OrderStatus.Cancelled)
                .Select(i => new { i.ProductId, i.ProductName }).Distinct().ToListAsync(ct))
                .Select(x => (x.ProductId, x.ProductName)).ToList();
        prompt.AppendLine(bought.Count == 0
            ? "For intent \"recommend\": this customer has no past orders (or isn't signed in), so say you need them to sign in and order first, or ask what they like; productIds = []."
            : $"For intent \"recommend\": this signed-in customer bought before: {string.Join(", ", bought.Select(b => b.Name))}. Use the accords of these perfumes to guess their taste, explain the link in the reply, and suggest up to 3 OTHER in-stock perfumes.");

        var turns = req.History.Where(h => h != null).Select(h => (h.Role, h.Text)).Append(("user", req.Message.Trim()));

        AiAnswer answer;
        try
        {
            answer = await _ai.AskAsync(prompt.ToString(), turns, ct);
        }
        catch (TimeoutException e)
        {
            _log.LogWarning(e, "AI timeout");
            return StatusCode(StatusCodes.Status504GatewayTimeout, new { error = "The assistant is taking too long to answer. Please try again in a moment; the rest of the shop works as usual." });
        }
        catch (AiUnavailableException e)
        {
            _log.LogWarning(e, "AI unavailable: {Reason}", e.Message);
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "The assistant is unavailable right now. You can still search, filter and buy as usual." });
        }

        // Trust nothing from the AI: keep only ids that are real, visible products, in the AI's order, without repeats
        var byId = catalog.ToDictionary(p => p.Id);
        var products = answer.ProductIds.Distinct().Where(byId.ContainsKey).Select(id => byId[id]);
        if (answer.Intent is "search" or "add_to_cart" or "recommend") products = products.Where(p => p.Stock > 0);
        if (answer.Intent == "recommend") products = products.Where(p => !bought.Any(b => b.Id == p.Id));   // never what they already own
        var shown = products.Take(answer.Intent == "add_to_cart" ? 1 : 3).ToList();
        // the AI only proposes; the bottle is added when the customer presses the confirm button (normal POST /Cart/Add)
        var quantity = shown.Count == 1 ? Math.Clamp(answer.Quantity, 1, Math.Min(CartService.MaxPerLine, shown[0].Stock)) : 1;
        if (answer.Intent == "add_to_cart" && shown.Count == 0)
            answer = answer with { Reply = "I couldn't find that perfume in stock, so there's nothing to add. Try another name, or browse the catalog." };

        var noMatch = answer.Intent == "search" && (answer.NoMatch || shown.Count == 0);
        if (answer.Intent == "recommend" && bought.Count > 0 && shown.Count == 0) noMatch = true;
        if (noMatch) shown.Clear();   // "no suitable perfume" must not come with product cards
        return Json(new
        {
            reply = noMatch ? "Sorry, I couldn't find a suitable perfume in our shop for that. Try describing it differently, or browse the catalog." : answer.Reply,
            intent = answer.Intent,
            noMatch,
            quantity,
            products = shown.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                brand = p.Brand,
                price = p.CurrentPrice(now),
                regularPrice = p.IsDiscountActive(now) ? p.Price : (decimal?)null,
                stock = p.Stock,
                imageUrl = p.ImageUrl,
                color = p.ColorHex,
                url = Url.Action("Details", "Products", new { id = p.Id }),
            }),
        });
    }
}
