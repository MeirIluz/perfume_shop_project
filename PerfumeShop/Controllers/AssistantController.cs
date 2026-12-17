using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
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

        var turns = req.History.Select(h => (h.Role, h.Text)).Append(("user", req.Message.Trim()));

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
        if (answer.Intent == "search") products = products.Where(p => p.Stock > 0);
        var shown = products.Take(3).ToList();

        var noMatch = answer.Intent == "search" && (answer.NoMatch || shown.Count == 0);
        return Json(new
        {
            reply = noMatch ? "Sorry, I couldn't find a suitable perfume in our shop for that. Try describing it differently, or browse the catalog." : answer.Reply,
            intent = answer.Intent,
            noMatch,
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
