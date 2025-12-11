using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace CalamityReliefConsole
{
 // Models
 public class User { public string UserId { get; set; } = Guid.NewGuid().ToString(); public string Username { get; set; } public string Password { get; set; } public string FullName { get; set; } public string Role { get; set; } public bool IsActive { get; set; } = true; public DateTime CreatedAt { get; set; } = DateTime.Now; public string AssignedCenterId { get; set; } public string AssignedCenterName { get; set; } }
 public class Donation { public string DonationId { get; set; } = Guid.NewGuid().ToString(); public string DonorId { get; set; } public string DonorName { get; set; } public DateTime DonationDate { get; set; } = DateTime.Now; public string Status { get; set; } = "Pending"; public Dictionary<string, int> Items { get; set; } = new(); public string Notes { get; set; } }
 public class InventoryItem { public string ItemName { get; set; } public int Quantity { get; set; } public string Category { get; set; } public DateTime LastUpdated { get; set; } = DateTime.Now; }
 public class ActivityLog { public string LogId { get; set; } = Guid.NewGuid().ToString(); public string UserId { get; set; } public string Username { get; set; } public string Action { get; set; } public DateTime Timestamp { get; set; } = DateTime.Now; }
 public class Distribution { public string DistributionId { get; set; } = Guid.NewGuid().ToString(); public string RecipientId { get; set; } public string RecipientName { get; set; } public int FamilyMembers { get; set; } public string CenterName { get; set; } public Dictionary<string, int> Items { get; set; } = new(); public DateTime DistributionDate { get; set; } = DateTime.Now; public string Status { get; set; } = "Completed"; }
 public class EvacuationCenter { public string CenterId { get; set; } = Guid.NewGuid().ToString(); public string CenterName { get; set; } public string Location { get; set; } public int Capacity { get; set; } public int CurrentOccupancy { get; set; } public string Status { get; set; } = "Active"; public string Coordinator { get; set; } }
 public class AssistanceRequest { public string RequestId { get; set; } = Guid.NewGuid().ToString(); public string RecipientId { get; set; } public string RecipientName { get; set; } public string RequestType { get; set; } public string Description { get; set; } public DateTime RequestDate { get; set; } = DateTime.Now; public string Status { get; set; } = "Pending"; public string Response { get; set; } }
 public class Announcement { public string AnnouncementId { get; set; } = Guid.NewGuid().ToString(); public string Message { get; set; } public DateTime CreatedAt { get; set; } = DateTime.Now; public List<string> TargetRoles { get; set; } = new() { "All" }; public string CreatedBy { get; set; } }

 // Console UI helpers
 public static class ConsoleUI
 {
 private static ConsoleColor? currentAccent = null;
 private static string currentSubtitle = null;

 public static void Clear() => Console.Clear();

 public static void SetRole(string role)
 {
 if (string.IsNullOrWhiteSpace(role)) { currentAccent = null; currentSubtitle = null; return; }
 currentSubtitle = $"Role: {role}";
 currentAccent = role switch
 {
 "LGU" => ConsoleColor.DarkCyan,
 "Donor" => ConsoleColor.Blue,
 "Staff" => ConsoleColor.Green,
 "Recipient" => ConsoleColor.Magenta,
 "Mayor" => ConsoleColor.Yellow,
 _ => ConsoleColor.Cyan
 };
 }

 public static void ClearRole() { currentAccent = null; currentSubtitle = null; }

 public static void WriteHeader(string title, string subtitle = null, ConsoleColor accent = ConsoleColor.Cyan)
 {
 if (currentAccent.HasValue && subtitle == null) { accent = currentAccent.Value; subtitle = currentSubtitle; }
 Console.Clear();
 int totalWidth = Math.Min(Math.Max(60, title.Length +20), Math.Max(60, Console.WindowWidth -4));
 string horizontal = new string('═', totalWidth);
 Console.ForegroundColor = accent;
 Console.WriteLine();
 Console.WriteLine("╔" + horizontal + "╗");
 string titleLine = title.Length > totalWidth ? Truncate(title, totalWidth) : title;
 int padLeft = (totalWidth - titleLine.Length) /2;
 Console.WriteLine("║" + new string(' ', padLeft) + titleLine + new string(' ', totalWidth - padLeft - titleLine.Length) + "║");
 if (!string.IsNullOrWhiteSpace(subtitle))
 {
 var sub = subtitle.Length > totalWidth ? Truncate(subtitle, totalWidth) : subtitle;
 int pad = (totalWidth - sub.Length) /2;
 Console.WriteLine("║" + new string(' ', pad) + sub + new string(' ', totalWidth - pad - sub.Length) + "║");
 }
 Console.WriteLine("╚" + horizontal + "╝");
 Console.ResetColor();
 Console.WriteLine();
 }

 public static string Prompt(string q) { Console.ForegroundColor = ConsoleColor.Magenta; Console.Write($"➤ {q}: "); Console.ResetColor(); return Console.ReadLine() ?? string.Empty; }

 public static string ReadPassword()
 {
 var sb = new StringBuilder(); bool visible = false;
 Console.ForegroundColor = ConsoleColor.Magenta; Console.Write("➤ Password (Tab to toggle visibility): "); Console.ResetColor();
 ConsoleKeyInfo key;
 while (true)
 {
 key = Console.ReadKey(true);
 if (key.Key == ConsoleKey.Enter) break;
 if (key.Key == ConsoleKey.Tab) { visible = !visible; RefreshPasswordDisplay(sb, visible); continue; }
 if (key.Key == ConsoleKey.Backspace) { if (sb.Length >0) sb.Length--; RefreshPasswordDisplay(sb, visible); continue; }
 if (!char.IsControl(key.KeyChar)) { sb.Append(key.KeyChar); Console.Write(visible ? key.KeyChar.ToString() : "*"); }
 }
 Console.WriteLine();
 return sb.ToString();
 }

 private static void RefreshPasswordDisplay(StringBuilder sb, bool visible)
 {
 Console.Write('\r');
 Console.Write(new string(' ', Console.WindowWidth -1));
 Console.Write('\r');
 Console.ForegroundColor = ConsoleColor.Magenta; Console.Write("➤ Password (Tab to toggle visibility): "); Console.ResetColor();
 if (visible) Console.Write(sb.ToString()); else Console.Write(new string('*', sb.Length));
 }

 public static void WriteInfo(string t) => Console.WriteLine(t);
 public static void WriteSuccess(string t) { Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine("✔ " + t); Console.ResetColor(); }
 public static void WriteWarning(string t) { Console.ForegroundColor = ConsoleColor.Yellow; Console.WriteLine("! " + t); Console.ResetColor(); }
 public static void WriteError(string t) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("✖ " + t); Console.ResetColor(); }

 public static void DrawBox(string title, List<string> lines)
 {
 int w = Math.Min(100, Math.Max(40, lines.Select(l => l?.Length ??0).DefaultIfEmpty(0).Max() +4));
 Console.WriteLine("╔" + new string('═', w) + "╗");
 Console.WriteLine("║ " + CenterText(title, w -2) + " ║");
 Console.WriteLine("╠" + new string('═', w) + "╣");
 foreach (var l in lines) Console.WriteLine("║ " + (l ?? string.Empty).PadRight(w -2) + " ║");
 Console.WriteLine("╚" + new string('═', w) + "╝");
 }

 public static void DrawTable(List<string> headers, List<List<string>> rows)
 {
 if (headers == null || headers.Count ==0) return;
 int cols = headers.Count; int[] widths = new int[cols];
 for (int c =0; c < cols; c++) widths[c] = headers[c].Length;
 foreach (var r in rows) for (int c =0; c < cols; c++) widths[c] = Math.Max(widths[c], (c < r.Count ? (r[c]?.Length ??0) :0));
 Console.WriteLine(string.Join(" | ", headers.Select((h, i) => h.PadRight(widths[i]))));
 Console.WriteLine(string.Join("-", widths.Select(w => new string('-', w +2))));
 foreach (var r in rows) Console.WriteLine(string.Join(" | ", Enumerable.Range(0, cols).Select(i => (i < r.Count ? r[i] : string.Empty).PadRight(widths[i]))));
 }

 public static void Pause(string message = "Press any key to continue...") { Console.WriteLine(); Console.WriteLine(message); Console.ReadKey(true); }
 public static string Truncate(string text, int max) { text ??= string.Empty; if (max <=0) return string.Empty; return text.Length <= max ? text : text.Substring(0, Math.Max(0, max -3)) + "..."; }
 private static string CenterText(string s, int width) { s ??= string.Empty; if (s.Length >= width) return s; int left = (width - s.Length) /2; return new string(' ', left) + s + new string(' ', width - s.Length - left); }
 public static void WriteSubHeader(string s) { Console.ForegroundColor = ConsoleColor.DarkCyan; Console.WriteLine($"-- {s} --"); Console.ResetColor(); }
 public static void WriteMenu(List<string> options) { for (int i =0; i < options.Count; i++) Console.WriteLine($" [{i +1}] {options[i]}"); }
 }

 // Data manager
 public class DataManager
 {
 private readonly string dataFolder;
 public DataManager() { dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CalamityReliefData"); if (!Directory.Exists(dataFolder)) Directory.CreateDirectory(dataFolder); }
 private string PathFor(string file) => System.IO.Path.Combine(dataFolder, file);
 public List<T> Load<T>(string file) { var p = PathFor(file); if (!File.Exists(p)) return new List<T>(); try { return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(p)) ?? new List<T>(); } catch { return new List<T>(); } }
 public void Save<T>(List<T> data, string file) { var p = PathFor(file); try { File.WriteAllText(p, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true })); } catch { } }
 public string GetDataFolderPath() => dataFolder;
 }

 // Relief service
 public class ReliefService
 {
 private readonly DataManager dm = new();
 private User currentUser;
 private List<User> users = new();
 private List<Donation> donations = new();
 private List<InventoryItem> inventory = new();
 private List<ActivityLog> logs = new();
 private List<Distribution> distributions = new();
 private List<EvacuationCenter> centers = new();
 private List<AssistanceRequest> requests = new();
 private List<Announcement> announcements = new();

 public ReliefService()
 {
 users = dm.Load<User>("users.json"); donations = dm.Load<Donation>("donations.json"); inventory = dm.Load<InventoryItem>("inventory.json"); logs = dm.Load<ActivityLog>("logs.json"); distributions = dm.Load<Distribution>("distributions.json"); centers = dm.Load<EvacuationCenter>("centers.json"); requests = dm.Load<AssistanceRequest>("requests.json"); announcements = dm.Load<Announcement>("announcements.json");
 }

 public void InitializeDefaults()
 {
 if (!users.Any())
 {
 users.Add(new User { Username = "admin", Password = "admin123", FullName = "LGU Administrator", Role = "LGU" });
 users.Add(new User { Username = "donor1", Password = "donor123", FullName = "John Donor", Role = "Donor" });
 users.Add(new User { Username = "staff1", Password = "staff123", FullName = "Jane Staff", Role = "Staff" });
 users.Add(new User { Username = "recipient1", Password = "recipient123", FullName = "Maria Recipient", Role = "Recipient" });
 users.Add(new User { Username = "mayor", Password = "mayor123", FullName = "Mayor Rodriguez", Role = "Mayor" });
 SaveAll();
 }
 if (!inventory.Any()) { inventory.Add(new InventoryItem { ItemName = "Rice (kg)", Quantity =0, Category = "Food" }); inventory.Add(new InventoryItem { ItemName = "Canned Goods", Quantity =0, Category = "Food" }); inventory.Add(new InventoryItem { ItemName = "Bottled Water (L)", Quantity =0, Category = "Water" }); SaveAll(); }
 }

 public User Authenticate(string username, string password) { var u = users.FirstOrDefault(x => x.Username == username && x.Password == password && x.IsActive); if (u != null) { currentUser = u; Log($"User logged in: {username}"); } return u; }
 public User GetCurrentUser() => currentUser;
 public List<User> GetUsers() => users; public List<Donation> GetDonations() => donations; public List<InventoryItem> GetInventory() => inventory; public List<ActivityLog> GetLogs() => logs; public List<Distribution> GetDistributions() => distributions; public List<EvacuationCenter> GetCenters() => centers; public List<AssistanceRequest> GetRequests() => requests; public List<Announcement> GetAnnouncements() => announcements.OrderByDescending(a => a.CreatedAt).ToList();
 public List<Announcement> GetAnnouncementsForRole(string role) => announcements.Where(a => a.TargetRoles.Contains("All") || a.TargetRoles.Contains(role)).OrderByDescending(a => a.CreatedAt).ToList();

 public void CreateUser(string username, string password, string fullName, string role) { users.Add(new User { Username = username, Password = password, FullName = fullName, Role = role }); SaveAll(); Log($"Created user: {username}"); }
 public void ToggleUserStatus(string userId) { var u = users.FirstOrDefault(x => x.UserId == userId); if (u == null) return; u.IsActive = !u.IsActive; SaveAll(); Log($"Toggled user {u.Username} -> {u.IsActive}"); }
 public void AddDonation(Donation d) { donations.Add(d); SaveAll(); Log($"Donation submitted: {d.DonationId}"); }
 public void ProcessDonation(string donationId, bool approve) { var d = donations.FirstOrDefault(x => x.DonationId == donationId); if (d == null) return; d.Status = approve ? "Approved" : "Rejected"; if (approve) { foreach (var kv in d.Items ?? new Dictionary<string, int>()) { var it = inventory.FirstOrDefault(i => string.Equals(i.ItemName, kv.Key, StringComparison.OrdinalIgnoreCase)); if (it != null) { it.Quantity += kv.Value; it.LastUpdated = DateTime.Now; } else inventory.Add(new InventoryItem { ItemName = kv.Key, Quantity = kv.Value, Category = "Other", LastUpdated = DateTime.Now }); } } SaveAll(); }
 public void RegisterCenter(string name, string location, int capacity, string coordinator) { centers.Add(new EvacuationCenter { CenterName = name, Location = location, Capacity = capacity, Coordinator = coordinator }); SaveAll(); }
 public void UpdateCenterStatus(string centerId, string newStatus) { var c = centers.FirstOrDefault(x => x.CenterId == centerId); if (c != null) { c.Status = newStatus; SaveAll(); } }
 public void RecordDistribution(string recipientId, int familyMembers, string centerName, Dictionary<string, int> items) { var recipient = users.FirstOrDefault(u => u.UserId == recipientId); var dist = new Distribution { RecipientId = recipientId, RecipientName = recipient?.FullName ?? "Unknown", FamilyMembers = familyMembers, CenterName = centerName, Items = items }; distributions.Add(dist); if (items != null) { foreach (var kv in items) { var it = inventory.FirstOrDefault(i => string.Equals(i.ItemName, kv.Key, StringComparison.OrdinalIgnoreCase)); if (it != null) { it.Quantity = Math.Max(0, it.Quantity - kv.Value); it.LastUpdated = DateTime.Now; } } } var search = (centerName ?? string.Empty).Trim(); var center = centers.FirstOrDefault(c => (!string.IsNullOrWhiteSpace(c.CenterId) && string.Equals(c.CenterId.Trim(), search, StringComparison.OrdinalIgnoreCase)) || (!string.IsNullOrWhiteSpace(c.CenterName) && string.Equals(c.CenterName.Trim(), search, StringComparison.OrdinalIgnoreCase))); if (center != null) { int add = Math.Max(1, familyMembers); if (center.Capacity >0) center.CurrentOccupancy = Math.Min(center.Capacity, center.CurrentOccupancy + add); else center.CurrentOccupancy += add; if (recipient != null) { recipient.AssignedCenterId = center.CenterId; recipient.AssignedCenterName = center.CenterName; } } else logs.Add(new ActivityLog { UserId = currentUser?.UserId ?? "System", Username = currentUser?.Username ?? "System", Action = $"RecordDistribution: center not found for '{centerName}'" }); SaveAll(); }
 public void SubmitRequest(string recipientId, string recipientName, string requestType, string description) { requests.Add(new AssistanceRequest { RecipientId = recipientId, RecipientName = recipientName, RequestType = requestType, Description = description }); SaveAll(); }
 public void ProcessRequest(string requestId, bool approve, string response) { var r = requests.FirstOrDefault(x => x.RequestId == requestId); if (r == null) return; r.Status = approve ? "Approved" : "Rejected"; r.Response = response; SaveAll(); }
 public void AddAnnouncement(string message) => AddAnnouncement(message, new List<string> { "All" });
 public void AddAnnouncement(string message, IEnumerable<string> targetRoles) { announcements.Add(new Announcement { Message = message, CreatedBy = currentUser?.FullName ?? "System", TargetRoles = new List<string>(targetRoles) }); SaveAll(); }
 public void Log(string action) { logs.Add(new ActivityLog { UserId = currentUser?.UserId ?? "System", Username = currentUser?.Username ?? "System", Action = action }); dm.Save(logs, "logs.json"); }
 public void SaveAll() { dm.Save(users, "users.json"); dm.Save(donations, "donations.json"); dm.Save(inventory, "inventory.json"); dm.Save(logs, "logs.json"); dm.Save(distributions, "distributions.json"); dm.Save(centers, "centers.json"); dm.Save(requests, "requests.json"); dm.Save(announcements, "announcements.json"); }
 public void ResetOperationalData() { donations = new List<Donation>(); inventory = new List<InventoryItem>(); logs = new List<ActivityLog>(); distributions = new List<Distribution>(); centers = new List<EvacuationCenter>(); requests = new List<AssistanceRequest>(); announcements = new List<Announcement>(); SaveAll(); }
 public void KeepOnlyAdmin() { var admin = users.FirstOrDefault(u => string.Equals(u.Username, "admin", StringComparison.OrdinalIgnoreCase) && u.Role == "LGU"); if (admin == null) users = new List<User> { new User { Username = "admin", Password = "admin123", FullName = "LGU Administrator", Role = "LGU" } }; else users = new List<User> { admin }; SaveAll(); }
 }

 // Console manager
 public class ConsoleManager
 {
 private readonly ReliefService svc = new();

 public void Run()
 {
 svc.InitializeDefaults();
 while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Calamity Relief Management System"); ConsoleUI.WriteMenu(new List<string> { "Login", "Exit" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") { if (Login()) ShowRoleMenu(); } else if (c == "2") break; }
 }

 private bool Login() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Login"); var username = ConsoleUI.Prompt("Username"); var pwd = ConsoleUI.ReadPassword(); var u = svc.Authenticate(username, pwd); if (u != null) { ConsoleUI.WriteSuccess($"Welcome {u.FullName}"); Thread.Sleep(600); return true; } ConsoleUI.WriteError("Invalid credentials or inactive account"); ConsoleUI.Pause(); return false; }

 private void ShowRoleMenu() { var cur = svc.GetCurrentUser(); if (cur == null) return; ConsoleUI.SetRole(cur.Role); while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader($"{cur.FullName} - {cur.Role}"); ShowRecentAnnouncements(); bool logout = false; switch (cur.Role) { case "LGU": logout = LGUMenu(); break; case "Donor": logout = DonorMenu(); break; case "Staff": logout = StaffMenu(); break; case "Recipient": logout = RecipientMenu(); break; case "Mayor": logout = MayorMenu(); break; default: ConsoleUI.WriteError("Unknown role"); logout = true; break; } if (logout) break; } ConsoleUI.ClearRole(); }

 private void ShowRecentAnnouncements() { var cur = svc.GetCurrentUser(); if (cur == null) return; var anns = svc.GetAnnouncementsForRole(cur.Role).Take(3).ToList(); if (!anns.Any()) return; ConsoleUI.WriteSubHeader("Recent Announcements"); foreach (var a in anns) ConsoleUI.WriteInfo($"• {a.Message} (By {a.CreatedBy} {a.CreatedAt:MMM dd})"); Console.WriteLine(); }

 // LGU menu
 private bool LGUMenu() { ConsoleUI.WriteMenu(new List<string> { "User Management", "View All Data", "Generate Reports", "System Configuration", "View Activity Logs", "Logout" }); var choice = ConsoleUI.Prompt("Select option"); switch (choice) { case "1": UserManagement(); break; case "2": ViewAllData(); break; case "3": Reports(); break; case "4": SystemConfiguration(); break; case "5": ViewActivityLogs(); break; case "6": return true; default: ConsoleUI.WriteError("Invalid option"); break; } return false; }

 private void UserManagement() { while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader("User Management"); ConsoleUI.WriteMenu(new List<string> { "View Users", "Create User", "Toggle User Status", "Remove all users except admin", "Back" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") { var users = svc.GetUsers(); var rows = users.Select(u => new List<string> { u.Username, u.FullName, u.Role, u.IsActive ? "Yes" : "No" }).ToList(); ConsoleUI.DrawTable(new List<string> { "Username", "Full Name", "Role", "Active" }, rows); ConsoleUI.Pause(); } else if (c == "2") { var username = ConsoleUI.Prompt("Username"); var pwd = ConsoleUI.ReadPassword(); var fullname = ConsoleUI.Prompt("Full name"); var role = ConsoleUI.Prompt("Role"); svc.CreateUser(username, pwd, fullname, role); ConsoleUI.WriteSuccess("User created"); ConsoleUI.Pause(); } else if (c == "4") { ConsoleUI.WriteWarning("This will delete all user accounts except the admin account."); var ok = ConsoleUI.Prompt("Type YES to confirm"); if (ok == "YES") { svc.KeepOnlyAdmin(); ConsoleUI.WriteSuccess("Cleared users; only admin remains."); } else ConsoleUI.WriteInfo("Canceled"); ConsoleUI.Pause(); } else if (c == "3") { var users = svc.GetUsers(); for (int i =0; i < users.Count; i++) ConsoleUI.WriteInfo($"[{i +1}] {users[i].Username} - {users[i].FullName} ({(users[i].IsActive ? "Active" : "Inactive")})"); var sel = ConsoleUI.Prompt("Select number"); if (int.TryParse(sel, out int idx) && idx >=1 && idx <= users.Count) { svc.ToggleUserStatus(users[idx -1].UserId); ConsoleUI.WriteSuccess("Toggled"); } else ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } else if (c == "5") break; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } } }

 private void ViewAllData() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("All Data Summary"); var info = new List<string> { $"Users: {svc.GetUsers().Count}", $"Donations: {svc.GetDonations().Count}", $"Inventory Items: {svc.GetInventory().Count}", $"Centers: {svc.GetCenters().Count}", $"Requests: {svc.GetRequests().Count}" }; ConsoleUI.DrawBox("System Snapshot", info); ConsoleUI.Pause(); }

 private void Reports() { while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Reports"); ConsoleUI.WriteMenu(new List<string> { "Donation Summary", "Distribution Summary", "Inventory Status", "Center Occupancy", "Request Statistics", "Back" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") DonationSummaryReport(); else if (c == "2") DistributionSummaryReport(); else if (c == "3") InventoryStatusReport(); else if (c == "4") CenterOccupancyReport(); else if (c == "5") RequestStatisticsReport(); else if (c == "6") break; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } } }

 private void DonationSummaryReport() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Donation Summary"); var donations = svc.GetDonations(); var approved = donations.Count(d => d.Status == "Approved"); var pending = donations.Count(d => d.Status == "Pending"); var rejected = donations.Count(d => d.Status == "Rejected"); var itemTotals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); foreach (var d in donations.Where(d => d.Status == "Approved")) foreach (var kv in d.Items ?? new Dictionary<string, int>()) itemTotals[kv.Key] = itemTotals.GetValueOrDefault(kv.Key) + kv.Value; var lines = new List<string> { $"Total donations: {donations.Count}", $"Approved: {approved}", $"Pending: {pending}", $"Rejected: {rejected}", "", "Top items:" }; foreach (var kv in itemTotals.OrderByDescending(kv => kv.Value).Take(10)) lines.Add($" - {kv.Key}: {kv.Value}"); ConsoleUI.DrawBox("Donation Summary", lines); ConsoleUI.Pause(); }

 private void DistributionSummaryReport() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Distribution Summary"); var dists = svc.GetDistributions(); var totalFamilies = dists.Sum(d => d.FamilyMembers); var totalRecipients = dists.Select(d => d.RecipientId).Distinct().Count(); var centerStats = dists.GroupBy(d => d.CenterName).Select(g => new { Center = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToList(); var lines = new List<string> { $"Total Distributions: {dists.Count}", $"Unique Recipients: {totalRecipients}", $"Total Family Members Served: {totalFamilies}", "", "Distributions by Center:" }; foreach (var s in centerStats) lines.Add($" • {s.Center}: {s.Count}"); ConsoleUI.DrawBox("Distribution Summary", lines); ConsoleUI.Pause(); }

 private void InventoryStatusReport() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Inventory Status"); var inv = svc.GetInventory(); var urgent = inv.Count(i => i.Quantity ==0); var low = inv.Count(i => i.Quantity >0 && i.Quantity <20); var good = inv.Count(i => i.Quantity >=20); var byCat = inv.GroupBy(i => i.Category).Select(g => new { Cat = g.Key, Items = g.Count(), Total = g.Sum(x => x.Quantity) }); var lines = new List<string> { $"Total Items: {inv.Count}", $"Urgent (0 qty): {urgent}", $"Low Stock (<20): {low}", $"Good Stock (≥20): {good}", "", "Stock by Category:" }; foreach (var c in byCat) lines.Add($" • {c.Cat}: {c.Items} items, {c.Total} total qty"); ConsoleUI.DrawBox("Inventory Status", lines); ConsoleUI.Pause(); }

 private void CenterOccupancyReport() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Center Occupancy"); var centersList = svc.GetCenters(); var totalCap = centersList.Sum(c => c.Capacity); var totalOcc = centersList.Sum(c => c.CurrentOccupancy); var lines = new List<string> { $"Total Centers: {centersList.Count}", $"Total Capacity: {totalCap}", $"Total Occupancy: {totalOcc}", "", "Centers:" }; foreach (var c in centersList) { double util = c.Capacity >0 ? (c.CurrentOccupancy *100.0 / c.Capacity) :0; lines.Add($" • {c.CenterName}: {c.CurrentOccupancy}/{c.Capacity} ({util:F0}%) - {c.Status}"); } ConsoleUI.DrawBox("Center Occupancy", lines); ConsoleUI.Pause(); }

 private void RequestStatisticsReport() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Request Statistics"); var reqs = svc.GetRequests(); var pending = reqs.Count(r => r.Status == "Pending"); var approved = reqs.Count(r => r.Status == "Approved"); var rejected = reqs.Count(r => r.Status == "Rejected"); var byType = reqs.GroupBy(r => r.RequestType).Select(g => new { Type = g.Key, Count = g.Count() }); var lines = new List<string> { $"Total Requests: {reqs.Count}", $"Pending: {pending}", $"Approved: {approved}", $"Rejected: {rejected}", "", "Requests by Type:" }; foreach (var t in byType) lines.Add($" • {t.Type}: {t.Count}"); ConsoleUI.DrawBox("Request Statistics", lines); ConsoleUI.Pause(); }

 private void SystemConfiguration() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("System Configuration"); ConsoleUI.DrawBox("Info", new List<string> { $"Data folder: {new DataManager().GetDataFolderPath()}" }); ConsoleUI.Pause(); }

 // Donor
 private bool DonorMenu() { ConsoleUI.WriteMenu(new List<string> { "Make Donation", "View My Donations", "View Inventory Needs", "Announcements", "Logout" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") MakeDonation(); else if (c == "2") ViewMyDonations(); else if (c == "3") ViewInventoryNeeds(); else if (c == "4") ViewAllAnnouncements(); else if (c == "5") return true; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } return false; }

 private void MakeDonation() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Make Donation"); var cur = svc.GetCurrentUser(); if (cur == null) { ConsoleUI.WriteError("No user"); return; } var items = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); var inv = svc.GetInventory(); if (inv != null && inv.Any()) { ConsoleUI.WriteSubHeader("Available items (pick by number) or type a new item name"); for (int i =0; i < inv.Count; i++) ConsoleUI.WriteInfo($"[{i +1}] {inv[i].ItemName} (Current: {inv[i].Quantity})"); Console.WriteLine(); } while (true) { var choice = ConsoleUI.Prompt("Select item number or enter item name (empty to finish)"); if (string.IsNullOrWhiteSpace(choice)) break; string itemName; if (int.TryParse(choice, out int num) && inv != null && num >=1 && num <= inv.Count) { var selected = inv[num -1]; itemName = string.IsNullOrWhiteSpace(selected.ItemName) ? ConsoleUI.Prompt("Selected unnamed item - enter a name").Trim() : selected.ItemName; } else itemName = choice.Trim(); var qtyS = ConsoleUI.Prompt($"Quantity for '{itemName}'"); if (!int.TryParse(qtyS, out int q) || q <=0) { ConsoleUI.WriteError("Invalid quantity"); continue; } items[itemName] = items.GetValueOrDefault(itemName) + q; ConsoleUI.WriteSuccess($"Added {itemName} x{q}"); } if (!items.Any()) { ConsoleUI.WriteWarning("No items"); ConsoleUI.Pause(); return; } var notes = ConsoleUI.Prompt("Notes (optional)"); var donation = new Donation { DonorId = cur.UserId, DonorName = cur.FullName, Items = items, Notes = notes }; svc.AddDonation(donation); ConsoleUI.WriteSuccess("Donation submitted (pending)"); ConsoleUI.Pause(); }

 private void ViewMyDonations() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("My Donations"); var cur = svc.GetCurrentUser(); var my = svc.GetDonations().Where(d => d.DonorId == cur.UserId).OrderByDescending(d => d.DonationDate).ToList(); if (!my.Any()) { ConsoleUI.WriteInfo("No donations"); ConsoleUI.Pause(); return; } var rows = my.Select(d => new List<string> { d.DonationDate.ToString("MMM dd, yyyy"), d.Status, string.Join(", ", (d.Items ?? new Dictionary<string, int>()).Select(kv => $"{kv.Key} x{kv.Value}")) }).ToList(); ConsoleUI.DrawTable(new List<string> { "Date", "Status", "Items" }, rows); ConsoleUI.Pause(); }

 private void ViewInventoryNeeds() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Inventory Needs"); var inv = svc.GetInventory().OrderBy(i => i.Quantity).ToList(); var rows = inv.Select(i => new List<string> { i.ItemName, i.Quantity.ToString(), i.Category, i.Quantity ==0 ? "URGENT" : i.Quantity <20 ? "Low" : "Good" }).ToList(); ConsoleUI.DrawTable(new List<string> { "Item", "Qty", "Category", "Status" }, rows); ConsoleUI.Pause(); }

 private void ViewAllAnnouncements() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Announcements"); var cur = svc.GetCurrentUser(); var anns = svc.GetAnnouncementsForRole(cur.Role); foreach (var a in anns) ConsoleUI.DrawBox($"{a.CreatedAt:MMM dd, yyyy} - By {a.CreatedBy}", new List<string> { a.Message }); ConsoleUI.Pause(); }

 // Staff
 private bool StaffMenu() { ConsoleUI.WriteMenu(new List<string> { "Process Donations", "Record Distribution", "Manage Inventory", "Manage Centers", "Process Requests", "Announcements", "Logout" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") ProcessDonations(); else if (c == "2") StaffRecordDistribution(); else if (c == "3") ManageInventory(); else if (c == "4") ManageCenters(); else if (c == "5") ProcessRequests(); else if (c == "6") ManageAnnouncements(); else if (c == "7") return true; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } return false; }

 private void ProcessDonations() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Process Donations"); var pending = svc.GetDonations().Where(d => d.Status == "Pending").ToList(); if (!pending.Any()) { ConsoleUI.WriteInfo("No pending donations"); ConsoleUI.Pause(); return; } var rows = pending.Select((d, i) => { string itemsSummary = "<no items>"; if (d.Items != null && d.Items.Any()) itemsSummary = string.Join(", ", d.Items.Select(kv => $"{kv.Key} x{kv.Value}")); itemsSummary = ConsoleUI.Truncate(itemsSummary,60); return new List<string> { (i +1).ToString(), d.DonorName, d.DonationDate.ToString("MMM dd"), itemsSummary }; }).ToList(); ConsoleUI.DrawTable(new List<string> { "#", "Donor", "Date", "Items" }, rows); var sel = ConsoleUI.Prompt("Select donation number to view details"); if (!int.TryParse(sel, out int idx) || idx <1 || idx > pending.Count) { ConsoleUI.WriteError("Invalid selection"); ConsoleUI.Pause(); return; } var donation = pending[idx -1]; var details = new List<string> { $"Donor: {donation.DonorName}", $"Date: {donation.DonationDate:MMM dd, yyyy}", $"Status: {donation.Status}", "Items:" }; if (donation.Items != null && donation.Items.Any()) foreach (var kv in donation.Items) details.Add($" • {kv.Key}: {kv.Value}"); else details.Add(" (no items recorded)"); if (!string.IsNullOrWhiteSpace(donation.Notes)) details.Add($"Notes: {donation.Notes}"); ConsoleUI.DrawBox("Donation Details", details); var action = ConsoleUI.Prompt("[A]pprove or [R]eject?").ToUpper(); if (action == "A") { svc.ProcessDonation(donation.DonationId, true); ConsoleUI.WriteSuccess("Donation approved and added to inventory!"); } else if (action == "R") { svc.ProcessDonation(donation.DonationId, false); ConsoleUI.WriteWarning("Donation rejected."); } else { ConsoleUI.WriteError("Invalid action"); } ConsoleUI.Pause(); }

 private void StaffRecordDistribution() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Record Distribution"); var recipients = svc.GetUsers().Where(u => u.Role == "Recipient").ToList(); if (!recipients.Any()) { ConsoleUI.WriteError("No recipients"); ConsoleUI.Pause(); return; } for (int i =0; i < recipients.Count; i++) ConsoleUI.WriteInfo($"[{i +1}] {recipients[i].FullName}"); var sel = ConsoleUI.Prompt("Select recipient"); if (!int.TryParse(sel, out int rIdx) || rIdx <1 || rIdx > recipients.Count) { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); return; } var recipient = recipients[rIdx -1]; var famS = ConsoleUI.Prompt("Number of family members"); if (!int.TryParse(famS, out int fam)) { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); return; } var centersList = svc.GetCenters(); if (!centersList.Any()) { ConsoleUI.WriteError("No centers registered"); ConsoleUI.Pause(); return; } for (int i =0; i < centersList.Count; i++) ConsoleUI.WriteInfo($"[{i +1}] {centersList[i].CenterName} - {centersList[i].Status}"); var cSel = ConsoleUI.Prompt("Choose center"); if (!int.TryParse(cSel, out int cIdx) || cIdx <1 || cIdx > centersList.Count) { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); return; } var centerName = centersList[cIdx -1].CenterName; var items = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); var inv = svc.GetInventory() ?? new List<InventoryItem>(); while (true) { if (inv.Any()) { ConsoleUI.WriteSubHeader("Available inventory (choose number) / type new name"); for (int i =0; i < inv.Count; i++) ConsoleUI.WriteInfo($"[{i +1}] {inv[i].ItemName} (Available: {inv[i].Quantity})"); Console.WriteLine(); } var choice = ConsoleUI.Prompt("Select item number or enter item name (empty to finish)"); if (string.IsNullOrWhiteSpace(choice)) break; string itemName; int available = int.MaxValue; if (int.TryParse(choice, out int num) && num >=1 && num <= inv.Count) { var selected = inv[num -1]; itemName = selected.ItemName; available = selected.Quantity; } else { itemName = choice.Trim(); var it = inv.FirstOrDefault(x => string.Equals(x.ItemName, itemName, StringComparison.OrdinalIgnoreCase)); if (it != null) available = it.Quantity; } var qS = ConsoleUI.Prompt(available == int.MaxValue ? $"Quantity for '{itemName}'" : $"Quantity for '{itemName}' (max {available})"); if (!int.TryParse(qS, out int q) || q <=0) { ConsoleUI.WriteError("Invalid quantity"); continue; } if (available != int.MaxValue && q > available) { ConsoleUI.WriteError("Requested quantity exceeds available stock"); continue; } items[itemName] = items.GetValueOrDefault(itemName) + q; ConsoleUI.WriteSuccess($"Added {itemName} x{q}"); } if (!items.Any()) { ConsoleUI.WriteWarning("No items"); ConsoleUI.Pause(); return; } svc.RecordDistribution(recipient.UserId, fam, centerName, items); ConsoleUI.WriteSuccess("Recorded distribution"); ConsoleUI.Pause(); }

 private void ManageInventory() { while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Manage Inventory"); ConsoleUI.WriteMenu(new List<string> { "View Inventory", "Add Inventory Item", "Update Item Quantity", "Back" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") { var inv = svc.GetInventory(); var rows = inv.Select((i, idx) => new List<string> { (idx +1).ToString(), i.ItemName ?? "", i.Quantity.ToString(), i.Category ?? "", i.LastUpdated.ToString("MMM dd, yyyy") }).ToList(); ConsoleUI.DrawTable(new List<string> { "#", "Item", "Qty", "Category", "Updated" }, rows); ConsoleUI.Pause(); } else if (c == "2") { var name = ConsoleUI.Prompt("Item name"); var cat = ConsoleUI.Prompt("Category (e.g., Food, Water, Hygiene)"); var qS = ConsoleUI.Prompt("Quantity"); if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(qS) || string.IsNullOrWhiteSpace(cat)) { ConsoleUI.WriteError("Name, quantity, and category are required"); ConsoleUI.Pause(); continue; } if (!int.TryParse(qS, out int qty) || qty <1) { ConsoleUI.WriteError("Quantity must be a positive number"); ConsoleUI.Pause(); continue; } svc.GetInventory().Add(new InventoryItem { ItemName = name.Trim(), Quantity = qty, Category = cat.Trim(), LastUpdated = DateTime.Now }); svc.SaveAll(); ConsoleUI.WriteSuccess("Item added"); ConsoleUI.Pause(); } else if (c == "3") { var inv2 = svc.GetInventory(); for (int i =0; i < inv2.Count; i++) ConsoleUI.WriteInfo($"[{i +1}] {inv2[i].ItemName} (Current: {inv2[i].Quantity})"); var sel = ConsoleUI.Prompt("Select item number to update"); if (int.TryParse(sel, out int idx) && idx >=1 && idx <= inv2.Count) { var item = inv2[idx -1]; var newQtyS = ConsoleUI.Prompt($"New quantity for '{item.ItemName}'"); if (int.TryParse(newQtyS, out int newQty) && newQty >=0) { item.Quantity = newQty; item.LastUpdated = DateTime.Now; svc.SaveAll(); ConsoleUI.WriteSuccess("Quantity updated"); } else ConsoleUI.WriteError("Invalid quantity"); } else ConsoleUI.WriteError("Invalid selection"); ConsoleUI.Pause(); } else if (c == "4") break; else { ConsoleUI.WriteError("Invalid option"); ConsoleUI.Pause(); } } }

 private void ManageCenters() { while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Manage Evacuation Centers"); ConsoleUI.WriteMenu(new List<string> { "View Centers", "Register Center", "Update Center Status", "Back" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") { var centers = svc.GetCenters(); var rows = centers.Select((c, idx) => new List<string> { (idx +1).ToString(), c.CenterName ?? "", c.Location ?? "", c.Capacity.ToString(), c.CurrentOccupancy.ToString(), c.Status ?? "", c.Coordinator ?? "" }).ToList(); ConsoleUI.DrawTable(new List<string> { "#", "Name", "Location", "Capacity", "Occupancy", "Status", "Coordinator" }, rows); ConsoleUI.Pause(); } else if (c == "2") { var name = ConsoleUI.Prompt("Center name"); if (string.IsNullOrWhiteSpace(name)) { ConsoleUI.WriteError("Name required"); ConsoleUI.Pause(); continue; } var loc = ConsoleUI.Prompt("Location"); var capS = ConsoleUI.Prompt("Capacity"); if (!int.TryParse(capS, out int cap)) { ConsoleUI.WriteError("Invalid capacity"); ConsoleUI.Pause(); continue; } var coord = ConsoleUI.Prompt("Coordinator"); svc.RegisterCenter(name, loc, cap, coord); ConsoleUI.WriteSuccess("Center registered"); ConsoleUI.Pause(); } else if (c == "3") { var centers = svc.GetCenters(); if (!centers.Any()) { ConsoleUI.WriteError("No centers"); ConsoleUI.Pause(); continue; } for (int i =0; i < centers.Count; i++) ConsoleUI.WriteInfo($"[{centers[i].CenterName} - {centers[i].Status}]"); var sel = ConsoleUI.Prompt("Select"); if (!int.TryParse(sel, out int idx) || idx <1 || idx > centers.Count) { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); continue; } var statuses = new List<string> { "Active", "Inactive", "Full" }; ConsoleUI.WriteMenu(statuses); var st = ConsoleUI.Prompt("New status"); if (!int.TryParse(st, out int si) || si <1 || si > statuses.Count) { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); continue; } svc.UpdateCenterStatus(centers[idx -1].CenterId, statuses[si -1]); ConsoleUI.WriteSuccess("Updated"); ConsoleUI.Pause(); } else if (c == "4") break; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); }
 }
 }

 private void ProcessRequests() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Process Assistance Requests"); var pending = svc.GetRequests().Where(r => r.Status == "Pending").ToList(); if (!pending.Any()) { ConsoleUI.WriteInfo("No pending requests"); ConsoleUI.Pause(); return; } var rows = pending.Select((r, i) => new List<string> { (i +1).ToString(), r.RecipientName, r.RequestType, r.RequestDate.ToString("MMM dd"), ConsoleUI.Truncate(r.Description,30) }).ToList(); ConsoleUI.DrawTable(new List<string> { "#", "Recipient", "Type", "Date", "Desc" }, rows); var sel = ConsoleUI.Prompt("Select request number to process"); if (int.TryParse(sel, out int idx) && idx >=1 && idx <= pending.Count) { var r = pending[idx -1]; ConsoleUI.WriteSubHeader("Request Details"); ConsoleUI.WriteInfo(r.Description); var act = ConsoleUI.Prompt("Approve (A) / Reject (R)").ToUpper(); var resp = ConsoleUI.Prompt("Response message"); if (act == "A") { svc.ProcessRequest(r.RequestId, true, resp); ConsoleUI.WriteSuccess("Approved"); } else if (act == "R") { svc.ProcessRequest(r.RequestId, false, resp); ConsoleUI.WriteWarning("Rejected"); } } else ConsoleUI.WriteError("Invalid selection"); ConsoleUI.Pause(); }

 private void ManageAnnouncements() { while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Manage Announcements"); ConsoleUI.WriteMenu(new List<string> { "View Announcements", "Post Announcement", "Back" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") { var anns = svc.GetAnnouncements(); var rows = anns.Select(a => new List<string> { a.CreatedAt.ToString("MMM dd, yyyy"), a.TargetRoles.Contains("All") ? "All Roles" : string.Join(", ", a.TargetRoles), a.Message }).ToList(); ConsoleUI.DrawTable(new List<string> { "Date", "Target Roles", "Message" }, rows); ConsoleUI.Pause(); } else if (c == "2") { var msg = ConsoleUI.Prompt("Announcement message"); if (string.IsNullOrWhiteSpace(msg)) { ConsoleUI.WriteError("Message cannot be empty"); ConsoleUI.Pause(); continue; } var rolesInput = ConsoleUI.Prompt("Target roles (comma-separated, or 'All' for all roles)"); List<string> targetRoles; if (rolesInput.Trim().Equals("All", StringComparison.OrdinalIgnoreCase)) targetRoles = new List<string> { "All" }; else targetRoles = rolesInput.Split(',').Select(r => r.Trim()).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToList(); if (!targetRoles.Any()) { ConsoleUI.WriteError("Invalid roles specified"); ConsoleUI.Pause(); continue; } svc.AddAnnouncement(msg, targetRoles); ConsoleUI.WriteSuccess("Announcement posted"); ConsoleUI.Pause(); } else if (c == "3") break; else { ConsoleUI.WriteError("Invalid option"); ConsoleUI.Pause(); }
 }
 }

 private bool RecipientMenu() { ConsoleUI.WriteMenu(new List<string> { "View My Distributions", "Submit Assistance Request", "View My Requests", "Emergency Contacts", "My Center", "Announcements", "Logout" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") { RecipientViewDistributions(); } else if (c == "2") { RecipientSubmitRequest(); } else if (c == "3") { RecipientViewRequests(); } else if (c == "4") { ViewEmergencyContacts(); } else if (c == "5") { ViewMyCenter(); } else if (c == "6") { ViewAllAnnouncements(); } else if (c == "7") return true; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } return false; }

 private void RecipientViewDistributions() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("My Distributions"); var cur = svc.GetCurrentUser(); if (cur == null) { ConsoleUI.WriteError("No user"); ConsoleUI.Pause(); return; } var my = svc.GetDistributions().Where(d => d.RecipientId == cur.UserId).OrderByDescending(d => d.DistributionDate).ToList(); if (!my.Any()) { ConsoleUI.WriteInfo("No distributions"); ConsoleUI.Pause(); return; } foreach (var d in my) { var lines = new List<string> { $"Date: {d.DistributionDate:MMM dd, yyyy}", $"Center: {d.CenterName}", $"Family: {d.FamilyMembers}", "Items:" }; foreach (var kv in d.Items ?? new Dictionary<string, int>()) lines.Add($" - {kv.Key}: {kv.Value}"); ConsoleUI.DrawBox($"Distribution {d.DistributionId.Substring(0,8)}", lines); Console.WriteLine(); } ConsoleUI.Pause(); }

 private void RecipientSubmitRequest() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Submit Assistance Request"); var cur = svc.GetCurrentUser(); if (cur == null) { ConsoleUI.WriteError("No user"); ConsoleUI.Pause(); return; } var types = new List<string> { "Medical", "Food", "Shelter", "Other" }; ConsoleUI.WriteMenu(types); var t = ConsoleUI.Prompt("Choose type"); if (!int.TryParse(t, out int ti) || ti <1 || ti > types.Count) { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); return; } var desc = ConsoleUI.Prompt("Description"); svc.SubmitRequest(cur.UserId, cur.FullName, types[ti -1], desc); ConsoleUI.WriteSuccess("Request submitted"); ConsoleUI.Pause(); }

 private void RecipientViewRequests() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("My Requests"); var cur = svc.GetCurrentUser(); if (cur == null) { ConsoleUI.WriteError("No user"); ConsoleUI.Pause(); return; } var my = svc.GetRequests().Where(r => r.RecipientId == cur.UserId).OrderByDescending(r => r.RequestDate).ToList(); if (!my.Any()) { ConsoleUI.WriteInfo("No requests"); ConsoleUI.Pause(); return; } var rows = my.Select(r => new List<string> { r.RequestDate.ToString("MMM dd, yyyy"), r.RequestType, r.Status, ConsoleUI.Truncate(r.Description,30), r.Response ?? "-" }).ToList(); ConsoleUI.DrawTable(new List<string> { "Date", "Type", "Status", "Desc", "Response" }, rows); ConsoleUI.Pause(); }

 private void ViewEmergencyContacts() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Emergency Contacts"); var contacts = new List<string> { "Emergency Hotline:911", "LGU Office: (033)123-4567", "Medical Emergency: (033)987-6543", "Fire Dept: (033)555-1234" }; ConsoleUI.DrawBox("Important Numbers", contacts); ConsoleUI.Pause(); }

 private void ViewMyCenter() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("My Evacuation Center"); var centersList = svc.GetCenters().Where(c => c.Status == "Active").ToList(); if (!centersList.Any()) { ConsoleUI.WriteInfo("No centers"); ConsoleUI.Pause(); return; } var rows = centersList.Select(c => new List<string> { c.CenterName, c.Location, c.Capacity.ToString(), c.CurrentOccupancy.ToString(), c.Coordinator }).ToList(); ConsoleUI.DrawTable(new List<string> { "Center", "Location", "Capacity", "Occupancy", "Coordinator" }, rows); ConsoleUI.Pause(); }

 private bool MayorMenu() { ConsoleUI.WriteMenu(new List<string> { "Strategic Overview", "Comprehensive Reports", "Activity Logs", "Manage Announcements", "View All Data", "Logout" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") { MayorStrategicOverview(); } else if (c == "2") { MayorComprehensiveReportsMenu(); } else if (c == "3") { ViewActivityLogs(); } else if (c == "4") { ManageAnnouncements(); } else if (c == "5") { ViewAllData(); } else if (c == "6") return true; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } return false; }

 private void MayorStrategicOverview() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Strategic Overview"); var donations = svc.GetDonations(); var distributions = svc.GetDistributions(); var inventory = svc.GetInventory(); var centersList = svc.GetCenters(); var requests = svc.GetRequests(); var lines = new List<string> { "--- DONATIONS ---", $"Total Donations: {donations.Count}", $"Approved: {donations.Count(d => d.Status == "Approved")}", $"Pending: {donations.Count(d => d.Status == "Pending")}", $"Rejected: {donations.Count(d => d.Status == "Rejected")}", "", "--- DISTRIBUTIONS ---", $"Total Distributions: {distributions.Count}", $"Families Served: {distributions.Sum(d => d.FamilyMembers)}", "", "--- INVENTORY ---", $"Total Inventory Items: {inventory.Count}", $"Urgent (0 qty): {inventory.Count(i => i.Quantity ==0)}", $"Low stock (<20): {inventory.Count(i => i.Quantity >0 && i.Quantity <20)}", "", "--- CENTERS (top utilization) ---" }; var centerStats = centersList.Select(c => new { c.CenterName, c.Capacity, c.CurrentOccupancy, Util = c.Capacity >0 ? (c.CurrentOccupancy *100.0 / c.Capacity) :0.0 }).OrderByDescending(x => x.Util).Take(5); foreach (var c in centerStats) lines.Add($"{c.CenterName}: {c.CurrentOccupancy}/{c.Capacity} ({c.Util:F0}% )"); lines.Add(""); lines.Add("Top Donated Items:"); var topDonated = donations.Where(d => d.Status == "Approved").SelectMany(d => d.Items ?? new Dictionary<string, int>()).GroupBy(k => k.Key).Select(g => new { Item = g.Key, Total = g.Sum(x => x.Value) }).OrderByDescending(x => x.Total).Take(5); foreach (var t in topDonated) lines.Add($" • {t.Item}: {t.Total}"); lines.Add(""); lines.Add("Top Distributed Items:"); var topDist = distributions.SelectMany(d => d.Items ?? new Dictionary<string, int>()).GroupBy(k => k.Key).Select(g => new { Item = g.Key, Total = g.Sum(x => x.Value) }).OrderByDescending(x => x.Total).Take(5); foreach (var t in topDist) lines.Add($" • {t.Item}: {t.Total}"); lines.Add(""); lines.Add("--- REQUESTS ---"); lines.Add($"Total Requests: {requests.Count}"); lines.Add($"Pending: {requests.Count(r => r.Status == "Pending")} | Approved: {requests.Count(r => r.Status == "Approved")} | Rejected: {requests.Count(r => r.Status == "Rejected")} "); ConsoleUI.DrawBox("Strategic Overview Dashboard", lines); ConsoleUI.Pause(); }

 private void MayorComprehensiveReportsMenu() { while (true) { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Comprehensive Reports (Mayor)"); ConsoleUI.WriteMenu(new List<string> { "Donation Summary", "Distribution Summary", "Inventory Status", "Center Occupancy", "Request Statistics", "Export Full Report (JSON)", "Back" }); var c = ConsoleUI.Prompt("Choose"); if (c == "1") DonationSummaryReport(); else if (c == "2") DistributionSummaryReport(); else if (c == "3") InventoryStatusReport(); else if (c == "4") CenterOccupancyReport(); else if (c == "5") RequestStatisticsReport(); else if (c == "6") ExportComprehensiveReport(); else if (c == "7") break; else { ConsoleUI.WriteError("Invalid"); ConsoleUI.Pause(); } } }

 private void ExportComprehensiveReport() { try { var users = svc.GetUsers(); var donations = svc.GetDonations(); var distributions = svc.GetDistributions(); var inventory = svc.GetInventory(); var centers = svc.GetCenters(); var requests = svc.GetRequests(); var announcements = svc.GetAnnouncements(); var report = new { GeneratedAt = DateTime.Now, Users = users, Donations = donations, Distributions = distributions, Inventory = inventory, Centers = centers, Requests = requests, Announcements = announcements }; var dm = new DataManager(); var baseFolder = dm.GetDataFolderPath(); var reportsFolder = Path.Combine(baseFolder, "reports"); if (!Directory.Exists(reportsFolder)) Directory.CreateDirectory(reportsFolder); var ts = DateTime.Now; var jsonFilename = Path.Combine(reportsFolder, $"comprehensive_report_{ts:yyyyMMdd_HHmmss}.json"); File.WriteAllText(jsonFilename, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true })); var md = new StringBuilder(); md.AppendLine("# Comprehensive Report"); md.AppendLine(); md.AppendLine($"**Generated:** {ts:yyyy-MM-dd HH:mm:ss}"); md.AppendLine(); md.AppendLine("## Users"); md.AppendLine($"- Total users: **{users.Count}**"); var byRole = users.GroupBy(u => u.Role).Select(g => new { Role = g.Key ?? "(none)", Count = g.Count() }).OrderByDescending(x => x.Count); foreach (var r in byRole) md.AppendLine($" - {r.Role}: {r.Count}"); md.AppendLine(); md.AppendLine("## Donations"); var approved = donations.Count(d => d.Status == "Approved"); var pending = donations.Count(d => d.Status == "Pending"); var rejected = donations.Count(d => d.Status == "Rejected"); md.AppendLine($"- Total donations: **{donations.Count}** "); md.AppendLine($"- Approved: **{approved}** "); md.AppendLine($"- Pending: **{pending}** "); md.AppendLine($"- Rejected: **{rejected}** "); md.AppendLine(); md.AppendLine("### Top Donated Items"); var topDonated = donations.Where(d => d.Status == "Approved").SelectMany(d => d.Items ?? new Dictionary<string, int>()).GroupBy(k => k.Key).Select(g => new { Item = g.Key, Total = g.Sum(x => x.Value) }).OrderByDescending(x => x.Total).Take(20); if (topDonated.Any()) { md.AppendLine("Item | Total"); md.AppendLine("--- | ---"); foreach (var t in topDonated) md.AppendLine($"{t.Item} | {t.Total}"); } else md.AppendLine("(no approved donations)"); md.AppendLine(); md.AppendLine("## Distributions"); md.AppendLine($"- Total distributions: **{distributions.Count}**"); md.AppendLine($"- Families served (sum): **{distributions.Sum(d => d.FamilyMembers)}**"); md.AppendLine(); md.AppendLine("### Top Distributed Items"); var topDist = distributions.SelectMany(d => d.Items ?? new Dictionary<string, int>()).GroupBy(k => k.Key).Select(g => new { Item = g.Key, Total = g.Sum(x => x.Value) }).OrderByDescending(x => x.Total).Take(20); if (topDist.Any()) { md.AppendLine("Item | Total"); md.AppendLine("--- | ---"); foreach (var t in topDist) md.AppendLine($"{t.Item} | {t.Total}"); } else md.AppendLine("(no distributions)"); md.AppendLine(); md.AppendLine("## Inventory"); md.AppendLine($"- Total inventory items: **{inventory.Count}**"); md.AppendLine(); md.AppendLine("Item | Qty | Category | Status"); md.AppendLine("--- | ---: | --- | ---"); foreach (var it in inventory.OrderBy(i => i.ItemName)) { var status = it.Quantity ==0 ? "URGENT" : it.Quantity <20 ? "Low" : "Good"; md.AppendLine($"{it.ItemName} | {it.Quantity} | {it.Category ?? "(none)"} | {status}"); } md.AppendLine(); md.AppendLine("## Evacuation Centers"); md.AppendLine("Center | Location | Capacity | Occupancy | Coordinator | Util%"); md.AppendLine("--- | --- | ---: | ---: | --- | ---"); foreach (var c in centers) { double util = c.Capacity >0 ? (c.CurrentOccupancy *100.0 / c.Capacity) :0.0; md.AppendLine($"{c.CenterName} | {c.Location} | {c.Capacity} | {c.CurrentOccupancy} | {c.Coordinator} | {util:F0}%"); } md.AppendLine(); md.AppendLine("## Assistance Requests"); md.AppendLine($"- Total requests: **{requests.Count}**"); md.AppendLine($"- Pending: **{requests.Count(r => r.Status == "Pending")}**, Approved: **{requests.Count(r => r.Status == "Approved")}**, Rejected: **{requests.Count(r => r.Status == "Rejected")}**"); md.AppendLine(); md.AppendLine("## Announcements (most recent)"); foreach (var a in announcements.Take(20)) md.AppendLine($"- {a.CreatedAt:yyyy-MM-dd} by {a.CreatedBy}: {a.Message}"); md.AppendLine(); var mdFilename = Path.Combine(reportsFolder, $"comprehensive_report_{ts:yyyyMMdd_HHmmss}.md"); File.WriteAllText(mdFilename, md.ToString()); ConsoleUI.WriteSuccess($"Exported comprehensive report to: {jsonFilename}"); ConsoleUI.WriteInfo($"Also created readable report: {mdFilename}"); } catch (Exception ex) { ConsoleUI.WriteError("Failed to export report: " + ex.Message); } ConsoleUI.Pause(); }

 private void ViewActivityLogs() { ConsoleUI.Clear(); ConsoleUI.WriteHeader("Activity Logs"); var logs = svc.GetLogs().OrderByDescending(l => l.Timestamp).Take(50).ToList(); if (!logs.Any()) { ConsoleUI.WriteInfo("No logs"); ConsoleUI.Pause(); return; } var rows = logs.Select(l => new List<string> { l.Timestamp.ToString("MMM dd HH:mm"), l.Username, ConsoleUI.Truncate(l.Action,60) }).ToList(); ConsoleUI.DrawTable(new List<string> { "Time", "User", "Action" }, rows); ConsoleUI.Pause(); }
 }

 class Program { static void Main(string[] args) { Console.OutputEncoding = Encoding.UTF8; var manager = new ConsoleManager(); manager.Run(); } }
}