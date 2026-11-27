using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HerbalShopInventory
{
    /// <summary>
    /// The one and only window. It is built in code (no designer file), so you can
    /// read the whole screen layout in this file.
    /// </summary>
    public class MainForm : Form
    {
        private readonly InventoryService _shop = new InventoryService();
        private bool _binding;   // true while a table is being refilled

        // top summary bar
        private Label lblTotal, lblValue, lblAlerts;
        private TabControl tabs;

        // Products tab
        private ComboBox cboType, cboCategory, cboFilterCategory, cboSort;
        private TextBox txtId, txtName, txtSearch;
        private NumericUpDown nudPrice, nudQuantity, nudExtra, nudReorder;
        private Label lblExtra;
        private DataGridView gridProducts;

        // Stock tab
        private ComboBox cboStockProduct;
        private NumericUpDown nudStockQty;
        private Label lblStockInfo;
        private DataGridView gridStock;

        // Monitoring tab
        private ComboBox cboMonitor;
        private DataGridView gridMonitor;

        // History tab
        private DataGridView gridHistory;

        public MainForm()
        {
            Text = "Herbal Shop Inventory System";
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(1020, 650);
            MinimumSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;

            _shop.LoadSampleData();

            BuildSummaryBar();
            BuildTabs();
            RefreshAll();
        }

        // =================================================================
        //  Layout
        // =================================================================

        private void BuildSummaryBar()
        {
            var panel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(ClientSize.Width, 70),
                BackColor = Color.FromArgb(46, 125, 50),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var bold = new Font("Segoe UI", 11f, FontStyle.Bold);
            lblTotal = new Label { AutoSize = true, ForeColor = Color.White, Font = bold, Location = new Point(15, 10) };
            lblValue = new Label { AutoSize = true, ForeColor = Color.White, Font = bold, Location = new Point(420, 10) };
            lblAlerts = new Label { AutoSize = true, ForeColor = Color.White, Location = new Point(15, 40) };

            panel.Controls.Add(lblTotal);
            panel.Controls.Add(lblValue);
            panel.Controls.Add(lblAlerts);
            Controls.Add(panel);
        }

        private void BuildTabs()
        {
            tabs = new TabControl
            {
                Location = new Point(0, 70),
                Size = new Size(ClientSize.Width, ClientSize.Height - 70),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(tabs);

            var tabProducts = new TabPage("Products");
            var tabStock = new TabPage("Stock");
            var tabMonitor = new TabPage("Monitoring");
            var tabHistory = new TabPage("History");
            tabs.TabPages.AddRange(new[] { tabProducts, tabStock, tabMonitor, tabHistory });

            BuildProductsTab(tabProducts);
            BuildStockTab(tabStock);
            BuildMonitoringTab(tabMonitor);
            BuildHistoryTab(tabHistory);
        }

        private void BuildProductsTab(TabPage page)
        {
            // ---- input form on the left
            cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cboType.Items.AddRange(new object[] { "Dried Herb", "Herbal Tea", "Herbal Oil" });
            cboType.SelectedIndex = 0;

            txtId = new TextBox();
            txtName = new TextBox();

            cboCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cboCategory.Items.AddRange(Enum.GetValues(typeof(Category)).Cast<object>().ToArray());
            cboCategory.SelectedIndex = 0;

            nudPrice = new NumericUpDown { Minimum = 0, Maximum = 10000000, DecimalPlaces = 2 };
            nudQuantity = new NumericUpDown { Minimum = 0, Maximum = 100000000 };
            nudExtra = new NumericUpDown { Minimum = 1, Maximum = 100000, Value = 1 };
            nudReorder = new NumericUpDown { Minimum = 0, Maximum = 100000, Value = 10 };

            int y = 15;
            AddRow(page, "Product type", cboType, y); y += 36;
            AddRow(page, "Product ID", txtId, y); y += 36;
            AddRow(page, "Name", txtName, y); y += 36;
            AddRow(page, "Category", cboCategory, y); y += 36;
            AddRow(page, "Price (₱)", nudPrice, y); y += 36;
            AddRow(page, "Starting qty", nudQuantity, y); y += 36;
            lblExtra = AddRow(page, "Pack size (g)", nudExtra, y); y += 36;
            AddRow(page, "Low-stock level", nudReorder, y); y += 46;

            var btnAdd = MakeButton("Add", 10, y);
            var btnUpdate = MakeButton("Update", 85, y);
            var btnDelete = MakeButton("Delete", 160, y);
            var btnClear = MakeButton("Clear", 235, y);
            page.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            var hint = new Label
            {
                Text = "Click a row in the table to edit or delete it.\nQuantity changes are done in the Stock tab.",
                Left = 10, Top = y + 45, Width = 310, Height = 50, ForeColor = Color.DimGray
            };
            page.Controls.Add(hint);

            // ---- search, filter and sort bar
            txtSearch = new TextBox { Left = 340, Top = 12, Width = 180 };
            var searchLabel = new Label { Text = "Search ID or name", Left = 340, Top = 38, AutoSize = true, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8f) };

            cboFilterCategory = new ComboBox { Left = 530, Top = 12, Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
            cboFilterCategory.Items.Add("All categories");
            cboFilterCategory.Items.AddRange(Enum.GetValues(typeof(Category)).Cast<object>().ToArray());
            cboFilterCategory.SelectedIndex = 0;

            cboSort = new ComboBox { Left = 670, Top = 12, Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
            cboSort.Items.AddRange(new object[] { "No sorting", "Name (A-Z)", "Price (low to high)", "Stock (high to low)" });
            cboSort.SelectedIndex = 0;

            page.Controls.AddRange(new Control[] { txtSearch, searchLabel, cboFilterCategory, cboSort });

            // ---- table
            gridProducts = CreateGrid(new Point(340, 62), new Size(630, 460));
            AddProductColumns(gridProducts);
            page.Controls.Add(gridProducts);

            // ---- events (attached last so setup does not trigger them)
            cboType.SelectedIndexChanged += (s, e) => UpdateExtraLabel();
            btnAdd.Click += (s, e) => Run(AddProduct);
            btnUpdate.Click += (s, e) => Run(UpdateProduct);
            btnDelete.Click += (s, e) => Run(DeleteProduct);
            btnClear.Click += (s, e) => ClearForm();
            txtSearch.TextChanged += (s, e) => ApplyProductFilter();
            cboFilterCategory.SelectedIndexChanged += (s, e) => ApplyProductFilter();
            cboSort.SelectedIndexChanged += (s, e) => ApplyProductFilter();
            gridProducts.SelectionChanged += (s, e) => FillFormFromSelection();
        }

        private void BuildStockTab(TabPage page)
        {
            page.Controls.Add(new Label { Text = "Product", Left = 10, Top = 19, AutoSize = true });
            cboStockProduct = new ComboBox { Left = 90, Top = 15, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };

            page.Controls.Add(new Label { Text = "Quantity", Left = 10, Top = 59, AutoSize = true });
            nudStockQty = new NumericUpDown { Left = 90, Top = 55, Width = 100, Minimum = 1, Maximum = 100000, Value = 1 };

            var btnIn = MakeButton("Stock In", 210, 53);
            var btnOut = MakeButton("Stock Out", 295, 53);
            lblStockInfo = new Label { Left = 410, Top = 19, Width = 550, Height = 25, ForeColor = Color.DimGray };

            page.Controls.AddRange(new Control[] { cboStockProduct, nudStockQty, btnIn, btnOut, lblStockInfo });

            gridStock = CreateGrid(new Point(10, 100), new Size(960, 420));
            AddProductColumns(gridStock);
            page.Controls.Add(gridStock);

            cboStockProduct.SelectedIndexChanged += (s, e) => UpdateStockInfo();
            btnIn.Click += (s, e) => Run(() => ChangeStock(true));
            btnOut.Click += (s, e) => Run(() => ChangeStock(false));
        }

        private void BuildMonitoringTab(TabPage page)
        {
            page.Controls.Add(new Label { Text = "Show", Left = 10, Top = 19, AutoSize = true });
            cboMonitor = new ComboBox { Left = 60, Top = 15, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            cboMonitor.Items.AddRange(new object[]
            {
                "Available products",
                "Out-of-stock products",
                "Low-stock products",
                "Dried herbs only (A-Z)"
            });
            cboMonitor.SelectedIndex = 0;
            page.Controls.Add(cboMonitor);

            gridMonitor = CreateGrid(new Point(10, 55), new Size(960, 465));
            AddProductColumns(gridMonitor);
            page.Controls.Add(gridMonitor);

            cboMonitor.SelectedIndexChanged += (s, e) => RefreshMonitor();
        }

        private void BuildHistoryTab(TabPage page)
        {
            gridHistory = CreateGrid(new Point(10, 10), new Size(960, 510));
            AddColumn(gridHistory, "Txn ID", "Id");
            AddColumn(gridHistory, "Date", "Date", "yyyy-MM-dd HH:mm");
            AddColumn(gridHistory, "Type", "Type");
            AddColumn(gridHistory, "Product ID", "ProductId");
            AddColumn(gridHistory, "Product", "ProductName");
            AddColumn(gridHistory, "Quantity", "Quantity");
            page.Controls.Add(gridHistory);
        }

        // ---- small layout helpers

        private Label AddRow(Control parent, string text, Control input, int y)
        {
            var label = new Label { Text = text, Left = 10, Top = y + 4, Width = 105 };
            input.Left = 120;
            input.Top = y;
            input.Width = 190;
            parent.Controls.Add(label);
            parent.Controls.Add(input);
            return label;
        }

        private Button MakeButton(string text, int x, int y)
        {
            return new Button { Text = text, Left = x, Top = y, Width = 70, Height = 32 };
        }

        private DataGridView CreateGrid(Point location, Size size)
        {
            var grid = new DataGridView
            {
                Location = location,
                Size = size,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoGenerateColumns = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            return grid;
        }

        private static void AddColumn(DataGridView grid, string header, string property, string format = null)
        {
            var column = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property };
            if (format != null) column.DefaultCellStyle.Format = format;
            grid.Columns.Add(column);
        }

        private void AddProductColumns(DataGridView grid)
        {
            AddColumn(grid, "ID", "Id");
            AddColumn(grid, "Name", "Name");
            AddColumn(grid, "Type", "ProductType");
            AddColumn(grid, "Category", "Category");
            AddColumn(grid, "Price", "Price", "N2");
            AddColumn(grid, "Qty", "Quantity");
            AddColumn(grid, "Low at", "ReorderLevel");
            AddColumn(grid, "Status", "Status");
            AddColumn(grid, "Pack", "PackInfo");
            AddColumn(grid, "Value", "TotalValue", "N2");
            grid.CellFormatting += ColorRowByStatus;
        }

        // Yellow row = low stock, pink row = out of stock.
        private void ColorRowByStatus(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;

            if (grid.Rows[e.RowIndex].DataBoundItem is HerbalProduct p)
            {
                if (p.IsOutOfStock) e.CellStyle.BackColor = Color.MistyRose;
                else if (p.IsLowStock) e.CellStyle.BackColor = Color.LemonChiffon;
            }
        }

        // =================================================================
        //  Actions (each one can throw InventoryException, shown by Run)
        // =================================================================

        // Runs an action and turns inventory rule errors into a friendly message box.
        private static void Run(Action action)
        {
            try
            {
                action();
            }
            catch (InventoryException ex)
            {
                MessageBox.Show(ex.Message, "Cannot complete action",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void AddProduct()
        {
            string id = txtId.Text;
            string name = txtName.Text;
            Category category = (Category)cboCategory.SelectedItem;
            decimal price = nudPrice.Value;
            int quantity = (int)nudQuantity.Value;
            int extra = (int)nudExtra.Value;

            HerbalProduct product;
            switch (cboType.SelectedIndex)
            {
                case 0: product = new DriedHerb(id, name, category, price, quantity, extra); break;
                case 1: product = new HerbalTea(id, name, category, price, quantity, extra); break;
                default: product = new HerbalOil(id, name, category, price, quantity, extra); break;
            }
            product.ReorderLevel = (int)nudReorder.Value;

            _shop.AddProduct(product);
            RefreshAll();
            ClearForm();
        }

        private void UpdateProduct()
        {
            HerbalProduct selected = SelectedProduct();
            if (selected == null)
                throw new InventoryException("Click a product in the table first.");

            string name = txtName.Text;
            decimal price = nudPrice.Value;
            Category category = (Category)cboCategory.SelectedItem;
            int reorder = (int)nudReorder.Value;

            _shop.Products.Update(selected.Id, p =>
            {
                p.Name = name;
                p.Price = price;
                p.Category = category;
                p.ReorderLevel = reorder;
            });

            RefreshAll();
            ClearForm();
        }

        private void DeleteProduct()
        {
            HerbalProduct selected = SelectedProduct();
            if (selected == null)
                throw new InventoryException("Click a product in the table first.");

            var answer = MessageBox.Show($"Delete {selected.Name}?", "Confirm delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            _shop.Products.Delete(selected.Id);
            RefreshAll();
            ClearForm();
        }

        private void ChangeStock(bool isStockIn)
        {
            var product = cboStockProduct.SelectedItem as HerbalProduct;
            if (product == null)
                throw new InventoryException("Choose a product first.");

            int quantity = (int)nudStockQty.Value;
            if (isStockIn) _shop.StockIn(product.Id, quantity);
            else _shop.StockOut(product.Id, quantity);

            RefreshAll();
        }

        // =================================================================
        //  Form helpers
        // =================================================================

        private HerbalProduct SelectedProduct()
        {
            return gridProducts.CurrentRow?.DataBoundItem as HerbalProduct;
        }

        private void UpdateExtraLabel()
        {
            switch (cboType.SelectedIndex)
            {
                case 0: lblExtra.Text = "Pack size (g)"; break;
                case 1: lblExtra.Text = "Tea bags per box"; break;
                default: lblExtra.Text = "Bottle size (ml)"; break;
            }
        }

        // When a row is clicked, copy its values into the form for editing.
        private void FillFormFromSelection()
        {
            if (_binding) return;
            HerbalProduct p = SelectedProduct();
            if (p == null) return;

            txtId.Text = p.Id;
            txtId.ReadOnly = true;
            txtName.Text = p.Name;
            cboCategory.SelectedItem = p.Category;
            nudPrice.Value = p.Price;
            nudQuantity.Value = p.Quantity;
            nudReorder.Value = p.ReorderLevel;

            if (p is DriedHerb d) { cboType.SelectedIndex = 0; nudExtra.Value = d.PackSizeGrams; }
            else if (p is HerbalTea t) { cboType.SelectedIndex = 1; nudExtra.Value = t.TeaBags; }
            else if (p is HerbalOil o) { cboType.SelectedIndex = 2; nudExtra.Value = o.VolumeMl; }

            // These cannot be changed on an existing product.
            cboType.Enabled = false;
            nudQuantity.Enabled = false;
            nudExtra.Enabled = false;
        }

        private void ClearForm()
        {
            txtId.Clear();
            txtId.ReadOnly = false;
            txtName.Clear();
            cboCategory.SelectedIndex = 0;
            nudPrice.Value = 0;
            nudQuantity.Value = 0;
            nudExtra.Value = 1;
            nudReorder.Value = 10;

            cboType.Enabled = true;
            nudQuantity.Enabled = true;
            nudExtra.Enabled = true;

            gridProducts.ClearSelection();
            gridProducts.CurrentCell = null;
        }

        // =================================================================
        //  Refreshing the screen
        // =================================================================

        private void RefreshAll()
        {
            ApplyProductFilter();
            RefreshStockCombo();
            GenericTools.Bind(gridStock, GenericTools.SortBy(_shop.Products.GetAll(), p => p.Name));
            RefreshMonitor();
            GenericTools.Bind(gridHistory, _shop.History);
            UpdateSummary();
        }

        private void ApplyProductFilter()
        {
            IEnumerable<HerbalProduct> items = _shop.Products.GetAll();

            string term = txtSearch.Text.Trim();
            if (term.Length > 0)
                items = items.Where(p => p.Matches(term));

            if (cboFilterCategory.SelectedIndex > 0)
            {
                Category chosen = (Category)cboFilterCategory.SelectedItem;
                items = items.Where(p => p.Matches(chosen));
            }

            List<HerbalProduct> result;
            switch (cboSort.SelectedIndex)
            {
                case 1: result = GenericTools.SortBy(items, p => p.Name); break;
                case 2: result = GenericTools.SortBy(items, p => p.Price); break;
                case 3: result = GenericTools.SortBy(items, p => p.Quantity, descending: true); break;
                default: result = items.ToList(); break;
            }

            _binding = true;
            GenericTools.Bind(gridProducts, result);
            gridProducts.ClearSelection();
            gridProducts.CurrentCell = null;
            _binding = false;
        }

        private void RefreshStockCombo()
        {
            string keepId = (cboStockProduct.SelectedItem as HerbalProduct)?.Id;

            cboStockProduct.Items.Clear();
            foreach (HerbalProduct p in GenericTools.SortBy(_shop.Products.GetAll(), x => x.Id))
                cboStockProduct.Items.Add(p);

            HerbalProduct match = cboStockProduct.Items.Cast<HerbalProduct>().FirstOrDefault(p => p.Id == keepId);
            if (match != null) cboStockProduct.SelectedItem = match;
            else if (cboStockProduct.Items.Count > 0) cboStockProduct.SelectedIndex = 0;

            UpdateStockInfo();
        }

        private void UpdateStockInfo()
        {
            var p = cboStockProduct.SelectedItem as HerbalProduct;
            lblStockInfo.Text = p == null
                ? ""
                : $"Current stock: {p.Quantity}  ({p.Status})   |   Low-stock level: {p.ReorderLevel}";
        }

        private void RefreshMonitor()
        {
            switch (cboMonitor.SelectedIndex)
            {
                case 0:
                    GenericTools.Bind(gridMonitor, _shop.InStock());
                    break;
                case 1:
                    GenericTools.Bind(gridMonitor, _shop.OutOfStock());
                    break;
                case 2:
                    GenericTools.Bind(gridMonitor, _shop.LowStock());
                    break;
                default:
                    // A comparer made for HerbalProduct sorts a list of DriedHerb (contravariance).
                    List<DriedHerb> herbs = _shop.Products.GetAll().OfType<DriedHerb>().ToList();
                    GenericTools.SortWith<DriedHerb>(herbs, Comparer<HerbalProduct>.Default);
                    GenericTools.Bind(gridMonitor, herbs);
                    break;
            }
        }

        private void UpdateSummary()
        {
            List<HerbalProduct> all = _shop.Products.GetAll();
            int low = GenericTools.CountWhere(all, p => p.IsLowStock);
            int outOf = GenericTools.CountWhere(all, p => p.IsOutOfStock);

            lblTotal.Text = $"Total products: {all.Count}     Low stock: {low}     Out of stock: {outOf}";
            lblValue.Text = $"Inventory value: ₱{_shop.TotalInventoryValue():N2}";

            // List<HerbalProduct> is accepted as IEnumerable<IEntity> (covariance).
            List<HerbalProduct> needRestock = _shop.LowStock().Concat(_shop.OutOfStock()).ToList();
            lblAlerts.Text = needRestock.Count == 0
                ? "All products are well stocked."
                : "Needs restocking: " + GenericTools.JoinIds(needRestock);
        }
    }
}
