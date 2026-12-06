// =============================================================================================
//  ScheduleLogic = purani Repositories/ScheduleLogic.cs ki copy (naam badle hain).
//  Isme database ka koi kaam nahi, sirf hisaab: din/time samajhna, capacity, price estimate.
//  Repositories folder delete karne par ye file isliye zaroori hai.
//
//    ScheduleLogic -> ScheduleLogic     RequestGroup -> RequestGroup
//    RequestItem   -> MyRequestItem       ShiftWindow  -> ShiftWindow      PriceLine -> PriceLine
// =============================================================================================
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace fyp2.Controllers
{
    // ============================================================================
    // ðŸ§  SCHEDULE LOGIC  (one place for ALL the matching rules)
    //
    // A resident request is made of "day groups". One group =
    //      days (Mon, Wed ...)  +  a time window (06:00 - 07:00)  +  the products wanted (Cow Milk 1 L ...)
    // Example:  Group 1 = Mon + Wed, 06:00-07:00, Cow Milk 1 L
    //           Group 2 = Tue,       18:00-19:00, Ghee 0.5 kg
    //
    // A provider is shown to the resident ONLY if, for EVERY group:
    //   1. the provider works on EVERY day of the group (his shifts),
    //   2. his shifts overlap the requested time window on each day,
    //   3. he sells EVERY product of the group (ProviderPrice rows),
    //   4. he still has a free 1-hour slot (max 6 residents per hour),
    // and the resident is inside the provider's service radius (checked in SQL).
    // ============================================================================

    public class MyRequestItem
    {
        public string ProductName { get; set; } = "";
        public decimal Quantity { get; set; } = 1;
    }

    public class RequestGroup
    {
        public List<string> Days { get; set; } = new();     // always 3 letters: Mon, Tue ...
        public string From { get; set; } = "06:00:00";      // HH:mm:ss
        public string To { get; set; } = "07:00:00";
        public List<MyRequestItem> Items { get; set; } = new();
    }

    public class ShiftWindow
    {
        public List<string> Days { get; set; } = new();
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
    }

    public class PriceLine
    {
        public string ProductName { get; set; } = "";
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public int DeliveriesPerWeek { get; set; }
        public decimal MonthlyAmount { get; set; }
    }

    public static class ScheduleLogic
    {
        public const int MaxResidentsPerHour = 6;
        public static readonly string[] Week = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        private static readonly string[] FullWeek = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        // ------------------------------------------------------------------ days
        /// <summary>"Monday" / "mon" / "MON" -> "Mon". Returns null when it is not a day.</summary>
        public static string? NormalizeDay(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            string v = value.Trim().ToLowerInvariant();
            if (v.Length < 3) return null;
            string p = v.Substring(0, 3);
            return Week.FirstOrDefault(d => d.ToLowerInvariant() == p);
        }

        public static string FullDayName(string shortDay)
        {
            int i = Array.IndexOf(Week, shortDay);
            return i >= 0 ? FullWeek[i] : shortDay;
        }

        /// <summary>
        /// "Mon,Tue" / "Monday, Wednesday" / "Daily" / "Weekdays" / "Mon-Fri" -> list of 3-letter days in week order.
        /// </summary>
        public static List<string> ExpandDays(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new List<string>();
            string s = text.Trim().ToLowerInvariant();

            if (s.Contains("daily") || s.Contains("everyday") || s.Contains("every day") || s == "all")
                return Week.ToList();
            if (s.Contains("weekday")) return Week.Take(5).ToList();
            if (s.Contains("weekend")) return Week.Skip(5).ToList();

            var range = Regex.Match(s, @"^\s*([a-z]{3,9})\s*(?:-|â€“|\bto\b)\s*([a-z]{3,9})\s*$");
            if (range.Success)
            {
                string? a = NormalizeDay(range.Groups[1].Value);
                string? b = NormalizeDay(range.Groups[2].Value);
                if (a != null && b != null)
                {
                    int ia = Array.IndexOf(Week, a), ib = Array.IndexOf(Week, b);
                    var list = new List<string>();
                    for (int i = ia; ; i = (i + 1) % 7) { list.Add(Week[i]); if (i == ib) break; }
                    return Week.Where(list.Contains).ToList();
                }
            }

            var found = new HashSet<string>();
            foreach (var token in s.Split(new[] { ',', ';', ' ', '/', '|', '&' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string? d = NormalizeDay(token);
                if (d != null) found.Add(d);
            }
            return Week.Where(found.Contains).ToList();
        }

        public static bool DayMatches(string? scheduleDays, string? requestedDay)
        {
            string? r = NormalizeDay(requestedDay);
            return r != null && ExpandDays(scheduleDays).Contains(r);
        }

        // ------------------------------------------------------------------ time
        public static bool TryParseTime(string? input, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(input)) return false;
            string t = input.Trim();
            if (DateTime.TryParse(t, out DateTime dt) && (t.Contains("AM", StringComparison.OrdinalIgnoreCase) || t.Contains("PM", StringComparison.OrdinalIgnoreCase)))
            {
                time = dt.TimeOfDay;
                return true;
            }
            if (TimeSpan.TryParse(t, out TimeSpan ts)) { time = ts; return true; }
            if (DateTime.TryParse(t, out dt)) { time = dt.TimeOfDay; return true; }
            return false;
        }

        public static string ToHms(TimeSpan t) => $"{(int)t.TotalHours % 24:00}:{t.Minutes:00}:{t.Seconds:00}";

        /// <summary>Minutes in which window [a1,a2) and [b1,b2) overlap. A window whose end is not after its start crosses midnight.</summary>
        public static double OverlapMinutes(TimeSpan a1, TimeSpan a2, TimeSpan b1, TimeSpan b2)
        {
            double Over(TimeSpan s1, TimeSpan e1, TimeSpan s2, TimeSpan e2)
            {
                var start = s1 > s2 ? s1 : s2;
                var end = e1 < e2 ? e1 : e2;
                return end > start ? (end - start).TotalMinutes : 0;
            }
            var day = TimeSpan.FromHours(24);
            var aParts = a2 > a1 ? new[] { (a1, a2) } : new[] { (a1, day), (TimeSpan.Zero, a2) };
            var bParts = b2 > b1 ? new[] { (b1, b2) } : new[] { (b1, day), (TimeSpan.Zero, b2) };
            double best = 0;
            foreach (var (as1, ae1) in aParts)
                foreach (var (bs1, be1) in bParts)
                    best = Math.Max(best, Over(as1, ae1, bs1, be1));
            return best;
        }

        // ------------------------------------------------------------------ products
        public static string NormalizeProduct(string? name)
        {
            string n = Regex.Replace((name ?? "").ToLowerInvariant(), "[^a-z0-9]", "");
            return n switch
            {
                "ghee" or "butter" or "butterghee" or "gheebutter" => "butterghee",
                "milkcow" or "cow" => "cowmilk",
                "goat" or "milkgoat" => "goatmilk",
                "camel" or "milkcamel" => "camelmilk",
                "thenews" or "news" => "thenews",
                "garbage" or "garbagecollector" or "wastecollection" => "garbagecollection",
                _ => n,
            };
        }

        public static bool IsGarbageService(string? serviceName)
        {
            string s = (serviceName ?? "").ToLowerInvariant();
            return s.Contains("garbage") || s.Contains("waste");
        }

        // ------------------------------------------------------------------ parsing
        public static List<RequestGroup> NormalizeGroups(IEnumerable<RequestGroup> groups)
        {
            var result = new List<RequestGroup>();
            foreach (var g in groups)
            {
                var days = g.Days.Select(NormalizeDay).Where(d => d != null).Select(d => d!).Distinct().ToList();
                days = Week.Where(days.Contains).ToList();
                if (days.Count == 0) continue;

                TryParseTime(g.From, out TimeSpan from);
                TryParseTime(g.To, out TimeSpan to);
                if (to <= from) to = from.Add(TimeSpan.FromHours(1));

                result.Add(new RequestGroup
                {
                    Days = days,
                    From = ToHms(from),
                    To = to.TotalHours >= 24 ? "23:59:00" : ToHms(to),
                    Items = g.Items.Where(i => !string.IsNullOrWhiteSpace(i.ProductName))
                                   .Select(i => new MyRequestItem { ProductName = i.ProductName.Trim(), Quantity = i.Quantity <= 0 ? 1 : i.Quantity })
                                   .ToList(),
                });
            }
            return result;
        }

        private static decimal ReadDecimal(JsonElement e)
        {
            if (e.ValueKind == JsonValueKind.Number && e.TryGetDecimal(out var d)) return d;
            if (e.ValueKind == JsonValueKind.String && decimal.TryParse(e.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var p)) return p;
            return 1;
        }

        private static JsonElement? Prop(JsonElement e, params string[] names)
        {
            if (e.ValueKind != JsonValueKind.Object) return null;
            foreach (var name in names)
                foreach (var p in e.EnumerateObject())
                    if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
            return null;
        }

        public static List<RequestGroup> GroupsFromElement(JsonElement groups)
        {
            var list = new List<RequestGroup>();
            if (groups.ValueKind != JsonValueKind.Array) return list;
            foreach (var ge in groups.EnumerateArray())
            {
                var g = new RequestGroup();
                var days = Prop(ge, "days", "selectedDays");
                if (days is { ValueKind: JsonValueKind.Array })
                    foreach (var d in days.Value.EnumerateArray()) g.Days.Add(d.GetString() ?? "");
                else if (days is { ValueKind: JsonValueKind.String })
                    g.Days.AddRange(ExpandDays(days.Value.GetString()));

                g.From = Prop(ge, "from", "fromTime")?.GetString() ?? g.From;
                g.To = Prop(ge, "to", "toTime")?.GetString() ?? g.To;

                var items = Prop(ge, "items", "products");
                if (items is { ValueKind: JsonValueKind.Array })
                    foreach (var ie in items.Value.EnumerateArray())
                    {
                        string name = Prop(ie, "productName", "name", "product")?.GetString() ?? "";
                        var q = Prop(ie, "quantity", "qty");
                        g.Items.Add(new MyRequestItem { ProductName = name, Quantity = q.HasValue ? ReadDecimal(q.Value) : 1 });
                    }
                list.Add(g);
            }
            return NormalizeGroups(list);
        }

        public static List<RequestGroup> GroupsFromJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<RequestGroup>();
            try
            {
                using var doc = JsonDocument.Parse(json);
                return GroupsFromElement(doc.RootElement);
            }
            catch { return new List<RequestGroup>(); }
        }

        public static string GroupsToJson(IEnumerable<RequestGroup> groups) =>
            JsonSerializer.Serialize(groups, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        /// <summary>The groups of an existing subscription. Old subscriptions (no groups_json) become ONE group built from schedule + visit time.</summary>
        public static List<RequestGroup> GroupsOfSubscription(string? schedule, string? visitTime, string? visitEndTime, string? groupsJson)
        {
            var fromJson = GroupsFromJson(groupsJson);
            if (fromJson.Count > 0) return fromJson;

            var days = ExpandDays(schedule);
            if (days.Count == 0) days = Week.ToList();
            TryParseTime(visitTime, out TimeSpan from);
            TryParseTime(visitEndTime, out TimeSpan to);
            if (to <= from) to = from.Add(TimeSpan.FromHours(1));
            return new List<RequestGroup> { new RequestGroup { Days = days, From = ToHms(from), To = ToHms(to) } };
        }

        public static List<string> AllDays(IEnumerable<RequestGroup> groups) =>
            Week.Where(groups.SelectMany(g => g.Days).Contains).ToList();

        public static (TimeSpan from, TimeSpan to) OuterWindow(IEnumerable<RequestGroup> groups)
        {
            TimeSpan min = TimeSpan.MaxValue, max = TimeSpan.MinValue;
            foreach (var g in groups)
            {
                TryParseTime(g.From, out var f); TryParseTime(g.To, out var t);
                if (f < min) min = f;
                if (t > max) max = t;
            }
            if (min == TimeSpan.MaxValue) { min = TimeSpan.FromHours(6); max = TimeSpan.FromHours(7); }
            return (min, max);
        }

        // ------------------------------------------------------------------ matching
        public static bool HasWorkingOverlap(IEnumerable<ShiftWindow> shifts, string day, TimeSpan from, TimeSpan to)
        {
            return WorkingIntervals(shifts, day, from, to).Count > 0;
        }

        public static List<(TimeSpan Start, TimeSpan End)> WorkingIntervals(
            IEnumerable<ShiftWindow> shifts, string day, TimeSpan from, TimeSpan to)
        {
            var intervals = new List<(TimeSpan Start, TimeSpan End)>();
            var midnight = TimeSpan.FromDays(1);
            int dayIndex = Array.IndexOf(Week, day);
            if (dayIndex < 0 || from < TimeSpan.Zero || to <= from || to > midnight) return intervals;

            string previousDay = Week[(dayIndex + Week.Length - 1) % Week.Length];
            var ranges = new List<(TimeSpan Start, TimeSpan End)>();
            foreach (var shift in shifts)
            {
                bool overnight = shift.End < shift.Start;
                if (shift.Days.Contains(day))
                {
                    ranges.Add((shift.Start, overnight ? midnight : shift.End));
                }
                if (overnight && shift.Days.Contains(previousDay))
                {
                    ranges.Add((TimeSpan.Zero, shift.End));
                }
            }

            foreach (var range in ranges.OrderBy(range => range.Start))
            {
                var start = range.Start > from ? range.Start : from;
                var end = range.End < to ? range.End : to;
                if (end <= start) continue;

                if (intervals.Count == 0 || start > intervals[^1].End)
                {
                    intervals.Add((start, end));
                }
                else if (end > intervals[^1].End)
                {
                    intervals[^1] = (intervals[^1].Start, end);
                }
            }

            return intervals;
        }

        public static IEnumerable<TimeSpan> HourSlots(TimeSpan from, TimeSpan to)
        {
            int startHour = (int)Math.Floor(from.TotalHours);
            int endHour = (int)Math.Ceiling(to.TotalHours);
            if (endHour <= startHour) endHour = startHour + 1;
            for (int h = startHour; h < endHour && h < 24; h++) yield return TimeSpan.FromHours(h);
        }

        /// <summary>
        /// Capacity: max 6 residents per 1-hour slot. A request still fits when, on EVERY requested day,
        /// at least one hourly slot touching the shift-validated window has a free place.
        /// </summary>
        public static (bool ok, int freePlaces) CheckCapacity(
            IEnumerable<RequestGroup> requested,
            IReadOnlyCollection<ShiftWindow> shifts,
            IReadOnlyList<List<RequestGroup>> existingSubscriptions)
        {
            int worstDayFree = MaxResidentsPerHour;
            foreach (var g in requested)
            {
                foreach (var day in g.Days)
                {
                    var bookingsBySlot = existingSubscriptions.SelectMany(sub => sub
                        .Where(group => group.Days.Contains(day))
                        .SelectMany(group => WorkingHourSlots(group, shifts, day)).Distinct())
                        .ToLookup(slot => slot);
                    int bestFreeThisDay = WorkingHourSlots(g, shifts, day)
                        .Select(slot => MaxResidentsPerHour - bookingsBySlot[slot].Count())
                        .DefaultIfEmpty(0).Max();
                    if (bestFreeThisDay <= 0) return (false, 0);
                    worstDayFree = Math.Min(worstDayFree, bestFreeThisDay);
                }
            }
            return (true, worstDayFree);
        }

        private static IEnumerable<TimeSpan> WorkingHourSlots(RequestGroup group, IEnumerable<ShiftWindow> shifts, string day)
        {
            if (!TryParseTime(group.From, out var from) || !TryParseTime(group.To, out var to))
                return Enumerable.Empty<TimeSpan>();
            if (to <= from) to = from.Add(TimeSpan.FromHours(1));

            return WorkingIntervals(shifts, day, from, to)
                .SelectMany(interval => HourSlots(interval.Start, interval.End));
        }

        // ------------------------------------------------------------------ price
        public static DateTime ReadStartDate(string? rawDate)
        {
            if (DateTime.TryParse(rawDate, out DateTime parsed))
            {
                return parsed.Date;
            }

            if (rawDate is { Length: >= 10 } &&
                DateTime.TryParseExact(rawDate[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime firstDay))
            {
                return firstDay;
            }

            return DateTime.Today;
        }

        /// <summary>Estimate scheduled deliveries from the start date through the end of its calendar month.</summary>
        public static (decimal monthly, decimal dailyRate, List<PriceLine> lines) Estimate(
            IEnumerable<RequestGroup> groups, IDictionary<string, decimal> priceByProduct, DateTime startDate)
        {
            int remainingDays = DateTime.DaysInMonth(startDate.Year, startDate.Month) - startDate.Day + 1;
            var calendarDays = Enumerable.Range(0, remainingDays)
                .Select(offset => startDate.AddDays(offset).ToString("ddd", CultureInfo.InvariantCulture))
                .ToArray();
            var lines = new List<PriceLine>();
            decimal weekly = 0;
            decimal monthly = 0;
            var serviceDays = new HashSet<string>();

            foreach (var g in groups)
            {
                foreach (var d in g.Days) serviceDays.Add(d);
                int deliveriesThisMonth = calendarDays.Count(day => g.Days.Contains(day));
                foreach (var item in g.Items)
                {
                    priceByProduct.TryGetValue(NormalizeProduct(item.ProductName), out decimal unit);
                    decimal perDelivery = item.Quantity * unit;
                    weekly += perDelivery * g.Days.Count;
                    decimal monthlyAmount = perDelivery * deliveriesThisMonth;
                    monthly += monthlyAmount;
                    lines.Add(new PriceLine
                    {
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = unit,
                        DeliveriesPerWeek = g.Days.Count,
                        MonthlyAmount = Math.Round(monthlyAmount, 2),
                    });
                }
            }
            decimal daily = serviceDays.Count > 0 ? Math.Round(weekly / serviceDays.Count, 2) : 0;
            return (Math.Round(monthly, 2), daily, lines);
        }

        /// <summary>"Cow Milk 1, Cheese 0.25" - short text stored in Subscription.product_details.</summary>
        public static string Describe(IEnumerable<RequestGroup> groups)
        {
            var parts = groups.SelectMany(g => g.Items)
                .GroupBy(i => i.ProductName, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.Key)
                .ToList();
            string text = parts.Count > 0 ? string.Join(", ", parts) : "Daily Service";
            return text.Length > 250 ? text.Substring(0, 250) : text;
        }
    }
}


