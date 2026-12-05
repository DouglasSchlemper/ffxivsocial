using FFXIVSocial.Core;
using FFXIVSocial;
using Newtonsoft.Json;

var count = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new Exception("FAIL: " + description);
    count++;
    Console.WriteLine("PASS: " + description);
}

foreach (var phrase in DefaultPhrases.Greetings().Concat(DefaultPhrases.Farewells()))
    Check(MessageRules.Validate(phrase) is null, "default phrase: " + phrase);
Check(MessageRules.Validate("Olá, pessoal! o/") is null, "Portuguese accents allowed");
Check(MessageRules.Validate("こんにちは！") is null, "Japanese allowed");
Check(MessageRules.Validate("/logout") is not null, "commands rejected");
Check(MessageRules.Validate("  /p test") is not null, "leading whitespace cannot hide a command");
Check(MessageRules.Validate("hello\n/logout") is not null, "newline command injection rejected");
Check(MessageRules.Validate("hello\r/logout") is not null, "CR command injection rejected");
Check(MessageRules.Validate("hello\0world") is not null, "NUL rejected");
Check(MessageRules.Validate("hello\u0002world\u0003") is not null, "SeString control payload rejected");
Check(MessageRules.Validate("hello\u202Eworld") is not null, "invisible direction override rejected");
Check(MessageRules.Validate("hello\u2028world") is not null, "Unicode line separator rejected");
Check(MessageRules.Validate("\ud800") is not null, "malformed UTF-16 rejected");
Check(MessageRules.Validate(" ") is not null, "empty message rejected");
Check(MessageRules.Validate(new string('a', 480)) is null, "UTF-8 boundary accepted");
Check(MessageRules.Validate(new string('a', 481)) is not null, "UTF-8 boundary enforced");
Check(MessageRules.Validate(new string('あ', 161)) is not null, "byte length, not character length");
Check(MessageRules.ParseLines(" hi\r\n\nbye\nhi ").SequenceEqual(["hi", "bye"]), "trim CRLF and deduplicate");

var bag = new ShuffleBag(new Random(42));
string[] phrases = ["hello", "hey", "hi"];
string? previous = null;
for (var cycle = 0; cycle < 100; cycle++)
{
    var drawn = Enumerable.Range(0, phrases.Length).Select(_ => bag.Next(phrases)!).ToArray();
    Check(drawn.Distinct().Count() == phrases.Length, "all phrases once per cycle " + cycle);
    Check(drawn[0] != previous, "no repeat across cycle boundary " + cycle);
    previous = drawn[^1];
}
Check(bag.Next([]) is null, "empty list sends nothing");
Check(bag.Next(["/logout", "\n", "safe"]) == "safe", "invalid imported messages filtered");
Check(bag.Next(["single"]) == "single" && bag.Next(["single"]) == "single", "single item list works");
Check(bag.Next(["new"]) == "new", "editing list invalidates old queue");
var preview = new ShuffleBag(new Random(42));
var live = new ShuffleBag(new Random(42));
var reference = new ShuffleBag(new Random(42));
for (var i = 0; i < 12; i++) preview.Next(phrases);
Check(live.Next(phrases) == reference.Next(phrases), "preview does not consume live sequence");

var clock = new FakeClock();
var cooldown = new SendCooldown(clock);
Check(cooldown.SecondsRemaining(3) == 0, "first send has no cooldown");
cooldown.MarkSent();
Check(cooldown.SecondsRemaining(3) == 3, "cooldown begins after successful send");
clock.Advance(2);
Check(cooldown.SecondsRemaining(3) == 1, "double click blocked during cooldown");
clock.Advance(1);
Check(cooldown.SecondsRemaining(3) == 0, "send allowed at exact cooldown boundary");
// Exercise the real configuration with the same JSON library used by Dalamud.
// Save to a real file and construct fresh instances to simulate game restarts.
var persistencePath = Path.Combine(Path.GetTempPath(), "ffxivsocial-persistence-" + Guid.NewGuid() + ".json");
try
{
    var config = new Configuration
    {
        Greetings = ["yo. Frase pessoal, sem exemplos."],
        Farewells = ["cya. Até a próxima!"],
        CooldownSeconds = 7,
    };
    for (var restart = 1; restart <= 4; restart++)
    {
        File.WriteAllText(persistencePath, JsonConvert.SerializeObject(config));
        config = JsonConvert.DeserializeObject<Configuration>(File.ReadAllText(persistencePath))!;
        config.Normalize();
        Check(config.Greetings.SequenceEqual(["yo. Frase pessoal, sem exemplos."]), "custom greetings survive restart " + restart);
        Check(config.Farewells.SequenceEqual(["cya. Até a próxima!"]), "custom farewells survive restart " + restart);
        Check(config.CooldownSeconds == 7, "cooldown survives restart " + restart);
    }
    config.Greetings.Clear();
    config.Farewells.Clear();
    File.WriteAllText(persistencePath, JsonConvert.SerializeObject(config));
    var empty = JsonConvert.DeserializeObject<Configuration>(File.ReadAllText(persistencePath))!;
    empty.Normalize();
    Check(empty.Greetings.Count == 0 && empty.Farewells.Count == 0, "intentionally empty saved lists stay empty on restart");
    var legacy = JsonConvert.DeserializeObject<Configuration>(
        "{\"$type\":\"FFXIVSocial.Configuration, FFXIVSocial\",\"Version\":1,\"Greetings\":[],\"Farewells\":[\"my own goodbye\"]}")!;
    legacy.Normalize();
    Check(legacy.Greetings.Count == 0, "legacy empty greeting list remains empty");
    Check(legacy.Farewells.SequenceEqual(["my own goodbye"]), "legacy personal farewell is not merged with examples");
    var fresh = new Configuration();
    Check(fresh.Greetings.SequenceEqual(DefaultPhrases.Greetings()), "first installation still has initial greetings");
    Check(fresh.Farewells.SequenceEqual(DefaultPhrases.Farewells()), "first installation still has initial farewells");
}
finally
{
    File.Delete(persistencePath);
}
Console.WriteLine($"\n{count} checks passed. No game client or outgoing chat used.");

sealed class FakeClock : TimeProvider
{
    private long timestamp;
    public override long TimestampFrequency => 1000;
    public override long GetTimestamp() => timestamp;
    public void Advance(int seconds) => timestamp += seconds * TimestampFrequency;
}
