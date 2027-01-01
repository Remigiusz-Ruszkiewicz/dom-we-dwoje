using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dom;

public enum Kind { Income, Jar, Bill, Expense, Buy, Stock, Goal, Saving }
public record Entry(Kind Type, string Name, decimal Amount, string Month = "", string Person = "",
    string Parent = "", string Category = "", string Unit = "", int Day = 0, bool Paid = false)
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Key() => string.Join(" ",Name.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries)).Normalize().ToUpperInvariant();
}

public record House
{
    public List<Entry> Items { get; init; } = [];
    public string[] People { get; init; } = ["Osoba 1","Osoba 2"];
    public IEnumerable<Entry> Get(Kind type,string month="") => Items.Where(i=>i.Type==type && (month=="" || i.Month==month));
    public decimal Sum(Kind type,string month="") => Get(type,month).Sum(i=>i.Amount);
    public decimal Available(string m) => Sum(Kind.Income,m)-Sum(Kind.Expense,m)-Sum(Kind.Bill,m)-Sum(Kind.Saving,m);
    public decimal Used(string parent) => Items.Where(i=>i.Parent==parent).Sum(i=>i.Amount);
    public Entry? Match(Entry item,Kind type) => Get(type).FirstOrDefault(i=>i.Key()==item.Key() && i.Unit==item.Unit);
    public House Remove(Entry item)
    {
        if(Items.Any(i=>i.Parent==item.Id)) throw new InvalidOperationException("Najpierw przenieś lub usuń powiązane wpisy.");
        return this with { Items=Items.Where(i=>i.Id!=item.Id).ToList() };
    }
    public House Put(Entry item)
    {
        if(item.Amount<0 || (item.Amount==0 && item.Type!=Kind.Stock) || string.IsNullOrWhiteSpace(item.Name))
            throw new InvalidOperationException("Podaj nazwę i poprawną ilość lub kwotę.");
        if(item.Parent!="" && !Items.Any(i=>i.Id==item.Parent && (item.Type==Kind.Saving ? i.Type==Kind.Goal : i.Type==Kind.Jar && i.Month==item.Month)))
            throw new InvalidOperationException("Wybierz istniejącą skarbonkę.");
        if(item.Type is Kind.Buy or Kind.Stock or Kind.Jar or Kind.Goal &&
           Get(item.Type,item.Month).Any(i=>i.Id!=item.Id && i.Key()==item.Key() && i.Unit==item.Unit))
            throw new InvalidOperationException("Taki wpis już istnieje. Zmień jego ilość lub nazwę.");
        return this with { Items=[..Items.Where(i=>i.Id!=item.Id),item] };
    }
    public House Buy(Entry entry)
    {
        if(entry.Type!=Kind.Buy || !Items.Contains(entry)) throw new InvalidOperationException("Lista już się zmieniła.");
        var stock=Match(entry,Kind.Stock);
        return Remove(entry).Put(stock==null ? entry with {Type=Kind.Stock,Person=""} : stock with {Amount=stock.Amount+entry.Amount});
    }
    public House CopyPlan(string from,string to)
    {
        var next=this;
        var ids=new Dictionary<string,string>{{"",""}};
        foreach(var jar in Get(Kind.Jar,from)){
            var dest=next.Get(Kind.Jar,to).FirstOrDefault(i=>i.Key()==jar.Key()) ?? jar with {Id=Guid.NewGuid().ToString("N"),Month=to};
            ids[jar.Id]=dest.Id;
            next=next.Put(dest);
        }
        foreach(var bill in Get(Kind.Bill,from))
            if(!next.Get(Kind.Bill,to).Any(i=>i.Key()==bill.Key() && i.Day==bill.Day))
                next=next.Put(bill with {Id=Guid.NewGuid().ToString("N"),Month=to,Parent=ids[bill.Parent],Paid=false});
        return next;
    }
    public string Encode()=>JsonSerializer.Serialize(this,DataJson.Default.House);
    public static House Decode(string s)=>s=="" ? new() : JsonSerializer.Deserialize(s,DataJson.Default.House)!;
}
[JsonSerializable(typeof(House))]
internal partial class DataJson : JsonSerializerContext {}
