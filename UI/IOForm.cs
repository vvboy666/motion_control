using Project.DLL;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Project.UI
{
    public partial class IOForm : Form
    {
        // IOForm 类，全局变量
        private const int tileWidth = 36;                               // 标题宽度
        private const int labelHeight = 14;                             // 标签高度
        private const int tileHeight = 36;                              // 标题高度
        private const int margin = 3;                                   // 边距
        private const int titleSafeOffset = 22;                         // 安全距离
        private const int panelSpacing = 1;                             // 面板间距

        private static readonly Dictionary<ushort, Dictionary<int, int>> cardOutputStates
            = new Dictionary<ushort, Dictionary<int, int>>();           // cardOutputStates 字典，板卡序号、位号、信号

        private readonly IO io = new IO();                              // IO 对象
        private readonly Dictionary<int, int> outputStates = new Dictionary<int, int>();    // outputStates 字典
        private readonly Timer refreshTimer = new Timer();              // 定时器

        public IOForm(ushort cardNo)                                    // 构造函数，默认创建对象自动调用
        {
            io.CardNo = cardNo;                                         // 板卡序号
            InitializeComponent();                                      // 初始化窗体组件

            refreshTimer.Interval = 100;                                // 刷新时间间隔
            refreshTimer.Tick += RefreshTimer_Tick;                     // 回调
            refreshTimer.Start();                                       // 定时器启动

            CreateInControls(48);                                       // CreateInControls，48 Iputs
            CreateOutControls(32);                                      // CreateOutControls，32 Outputs

            // 窗口拖动、大小改变，重新生成
            Resize += (s, e) =>
            {
                SaveOutputStates();                                     // 保存输出状态
                CreateInControls(48);                                   // CreateInControls，48 Iputs
                CreateOutControls(32);                                  // CreateOutControls，32 Outputs
            };
        }

        private Dictionary<int, int> GetCardOutputCache()               // 获取 GetCardOutputCache
        {
            if (!cardOutputStates.ContainsKey(io.CardNo))               // 判断是否存在
                cardOutputStates[io.CardNo] = new Dictionary<int, int>();// 创建 Dictionary<int, int>() 字典对象

            return cardOutputStates[io.CardNo];                         // 返回 Dictionary<int, int>() 字典对象
        }

        private void SaveOutputStates()                                 // SaveOutputStates
        {
            outputStates.Clear();                                       // 输出状态清楚

            Dictionary<int, int> cache = GetCardOutputCache();          // Dictionary<int, int> 字典对象

            foreach (Button btn in groupBox2.Controls.OfType<Button>()) // foreach 循环
            {
                if (!btn.Name.StartsWith("Out_")) continue;             // 检查

                string suffix = btn.Name.Substring(4);                  // 第 4 个字符开始至末尾
                int idx;                                                // 索引

                if (!int.TryParse(suffix, out idx)) continue;           // 检查

                int state = GetButtonUiState(btn);                      // 按钮状态

                outputStates[idx] = state;                              // 更新 outputStates，UI 界面读取内存区
                cache[idx] = state;                                     // 更新 cache，数据缓存区，避免频繁读取硬件 IO 状态
            }
        }

        private static int GetButtonUiState(Button btn)                 // 获取 GetButtonUiState
        {
            return btn.Tag is int ? (int)btn.Tag : 0;                   // 三元表达式，返回 button Tag
        }


        private int ReadOutputStateFromHardware(int displayIndex)       // 获取 ReadOutputStateFromHardware
        {
            try                                                         // try 块
            {
                int hw = IODLL.ReadOutput(io.CardNo, displayIndex);     // 底层调用 dmc1c80.d1c80_read_outbit，读取输出引脚状态

                return IODLL.HardwareToUiState(hw);                     // 硬件读值转界面状态，功能类似中间层，状态转换
            }
            catch                                                       // catch 块
            {
                return -1;                                              // 返回 -1
            }
        }

        private int GetOutputState(int displayIndex)                    // GetOutputState
        {
            if (outputStates.ContainsKey(displayIndex))                 // (outputStates.ContainsKey(displayIndex))
                return outputStates[displayIndex];                      // 返回 outputStates[displayIndex]

            Dictionary<int, int> cache = GetCardOutputCache();          // 返回 Dictionary<int, int> 字典对象

            if (cache.ContainsKey(displayIndex))                        // (cache.ContainsKey(displayIndex))
                return cache[displayIndex];                             // 返回 cache[displayIndex]

            int hwState = ReadOutputStateFromHardware(displayIndex);    // ReadOutputStateFromHardware

            if (hwState >= 0)                                           // bits 位，-1 表示失败
            {
                cache[displayIndex] = hwState;                          // 状态赋值

                return hwState;                                         // 返回 hwState
            }
            return 0;                                                   // 返回 0
        }

        private void RefreshTimer_Tick(object sender, EventArgs e)      // RefreshTimer_Tick
        {
            RefreshInputs();                                            // 刷新输入
            RefreshOutputs();                                           // 刷新输出
        }

        private void RefreshInputs()                                    // RefreshInputs
        {
            foreach (Panel item in groupBox1.Controls.OfType<Panel>())  // foreach 循环
            {
                if (!item.Name.StartsWith("IN_Panel_")) continue;       // 检查

                string suffix = item.Name.Substring(9);                 // 第 9 个字符开始至末尾

                int idx;                                                // 索引

                if (!int.TryParse(suffix, out idx)) continue;           // 检查

                PictureBox pb = item.Controls.OfType<PictureBox>().FirstOrDefault();            // PictureBox 类型对象

                if (pb == null) continue;                               // 检查

                try                                                     // try 块
                {
                    int val = IODLL.ReadInput(io.CardNo, idx);          // 调用 dmc1c80.d1c80_read_inbit
                    Image img = val == 0 ? Properties.Resources.io1 : Properties.Resources.io;  // 三元表达式，更新图片
                    if (pb.Image != img)                                // (pb.Image != img)
                        pb.Image = img;                                 // 更新
                }
                catch                                                   // catch 块
                {
                }
            }
        }

        private void RefreshOutputs()                                   // RefreshOutputs
        {
            Dictionary<int, int> cache = GetCardOutputCache();          // 返回 Dictionary<int, int> 字典对象

            foreach (Button btn in groupBox2.Controls.OfType<Button>()) // foreach 循环
            {
                if (!btn.Name.StartsWith("Out_")) continue;             // 检查

                string suffix = btn.Name.Substring(4);                  // 第 4 个字符开始至末尾
                int idx;                                                // 索引

                if (!int.TryParse(suffix, out idx)) continue;           // 检查

                int hwState = ReadOutputStateFromHardware(idx);         // 调用 dmc1c80.d1c80_read_outbit

                if (hwState < 0) continue;                              // 检查

                cache[idx] = hwState;                                   // 赋值

                if (GetButtonUiState(btn) == hwState) continue;         // 检查

                btn.Tag = hwState;                                      // Tag 设置

                try                                                     // try 块
                {
                    btn.Image = hwState == 1 ? Properties.Resources.io1 : Properties.Resources.io;  // 三元表达式，更新图片
                }
                catch                                                   // catch 块
                {
                }
            }
        }

        private void CreateInControls(int count)                        // CreateInControls，输入控制控件
        {
            if (count <= 0) return;                                                                 // count，创建数量

            var toRemove = groupBox1.Controls.OfType<Control>()
                .Where(c => c.Name != null && c.Name.StartsWith("IN_Panel_")).ToList();             // 筛选
            foreach (var c in toRemove) groupBox1.Controls.Remove(c);                               // 移除控件

            int usableWidth = Math.Max(1, groupBox1.ClientSize.Width - margin * 2);                 // usableWidth，可用宽度
            int cols = Math.Max(1, usableWidth / (tileWidth + margin));                             // cols，列数
            int totalWidth = cols * tileWidth + (cols - 1) * margin;                                // totalWidth，总计宽度
            int startX = (groupBox1.ClientSize.Width - totalWidth) / 2;                             // startX，输入控件起始位置

            startX = Math.Max(margin, startX);                                                      // 选择

            for (int i = 0; i < count; i++)                                                         // for 循环
            {
                int col = i % cols;                                                                 // 列数
                int row = i / cols;                                                                 // 行数
                int x = startX + col * (tileWidth + margin);                                        // x
                int y = titleSafeOffset + row * (tileHeight + labelHeight + margin);                // y

                Panel item = new Panel();                                                           // 创建 Panel 对象
                item.Name = "IN_Panel_" + i;                                                        // 设置名称
                item.Size = new Size(tileWidth, labelHeight + tileHeight + panelSpacing);           // 设置尺寸
                item.Location = new Point(x, y);                                                    // 设置位置

                Label lbl = new Label();                                                            // 创建 Label 对象
                lbl.Name = "IN_Label_" + i;                                                         // 设置名称
                lbl.Text = "IN-" + i;                                                               // 设置文本
                lbl.AutoSize = false;                                                               // 设置尺寸自适应
                lbl.TextAlign = ContentAlignment.MiddleCenter;                                      // 设置文本居中
                lbl.Size = new Size(tileWidth, labelHeight);                                        // 设置尺寸
                lbl.Location = new Point(0, 0);                                                     // 设置位置
                lbl.Font = new Font(lbl.Font.FontFamily, 6.75f);                                    // 设置字体

                PictureBox pb = new PictureBox();                                                   // 创建 PictureBox 对象
                pb.Name = "IN_Picture_" + i;                                                        // 设置名称
                pb.Size = new Size(tileWidth, tileHeight);                                          // 设置尺寸
                pb.Location = new Point(0, labelHeight + panelSpacing);                             // 设置位置
                pb.SizeMode = PictureBoxSizeMode.Zoom;                                              // 设置模式

                try                                                                                 // try 块
                {
                    pb.Image = Properties.Resources.io;                                             // 更新图片，默认初始状态
                }
                catch                                                                               // catch 块
                {
                    pb.BackColor = Color.LightGray;                                                 // 颜色设置，浅灰
                }

                item.Controls.Add(lbl);                                                             // 添加标签
                item.Controls.Add(pb);                                                              // 添加图片
                groupBox1.Controls.Add(item);                                                       // 添加元素
            }
        }
        private void CreateOutControls(int count)                                                   // CreateOutControls，输出控制控件
        {
            if (count <= 0) return;                                                                 // count，创建数量

            var toRemove = groupBox2.Controls.OfType<Control>()
                .Where(c => c.Name != null && c.Name.StartsWith("Out_")).ToList();                  // 筛选
            foreach (var c in toRemove) groupBox2.Controls.Remove(c);                               // 移除控件

            int btnWidth = 70;                                                                      // btnWidth，按钮宽度
            int usableWidth = Math.Max(1, groupBox2.ClientSize.Width - margin * 2);                 // usableWidth，可用宽度
            int cols = Math.Max(1, usableWidth / (btnWidth + margin));                              // cols，列数
            int rows = (count + cols - 1) / cols;                                                   // rows，行数
            int availableHeight = groupBox2.ClientSize.Height - titleSafeOffset - margin;           // availableHeight，可用高度
            int spacing = 4;                                                                        // spacing，间隔
            int btnHeight = (availableHeight - (rows - 1) * spacing) / rows;                        // btnHeight，高度
            btnHeight = Math.Max(30, Math.Min(40, btnHeight));                                      // 选择

            int totalWidth = cols * btnWidth + (cols - 1) * margin;                                 // totalWidth，总结宽度
            int startX = (groupBox2.ClientSize.Width - totalWidth) / 2;                             // startX，起始位置
            startX = Math.Max(margin, startX);                                                      // 选择

            for (int i = 0; i < count; i++)                                                         // for 循环
            {
                int col = i % cols;                                                                 // 列数
                int row = i / cols;                                                                 // 行数
                int x = startX + col * (btnWidth + margin);                                         // x
                int y = titleSafeOffset + row * (btnHeight + spacing);                              // y

                int state = GetOutputState(i);                                                      // GetOutputState

                Button btn = new Button();                                                          // 创建 button 对象
                btn.Name = "Out_" + i;                                                              // 按钮名称
                btn.Size = new Size(btnWidth, btnHeight);                                           // 按钮尺寸
                btn.Location = new Point(x, y);                                                     // 按钮位置
                btn.Text = "Out-" + i;                                                              // 按钮文本
                btn.TextAlign = ContentAlignment.MiddleCenter;                                      // 文本位置
                btn.ImageAlign = ContentAlignment.MiddleLeft;                                       // 图片位置
                btn.TextImageRelation = TextImageRelation.ImageBeforeText;                          // 图片关联
                btn.Font = new Font(btn.Font.FontFamily, 7);                                        // 字体设置
                btn.UseVisualStyleBackColor = false;                                                // 设置可视化背景样式
                btn.BackColor = Color.White;                                                        // 设置背景颜色
                btn.Tag = state;                                                                    // Tag 设置

                try                                                                                 // try 块
                {
                    btn.Image = state == 1 ? Properties.Resources.io1 : Properties.Resources.io;    // 三元表达式，state 更新图片
                }
                catch                                                                               // catch 块
                {
                    btn.BackColor = Color.LightGray;                                                // 设置颜色，浅灰
                }

                btn.Click += OutButton_Click;                                                       // 回调 OutButton_Click
                groupBox2.Controls.Add(btn);                                                        // 添加按钮控件
            }
        }

        private void OutButton_Click(object sender, EventArgs e)        // OutButton_Click，输出控制
        {
            Button b = sender as Button;                                // 强制类型转换

            if (b == null) return;                                      // 返回 null

            string suffix = b.Name.Substring(4);                        // 第 4 个字符开始至末尾
            int outNo;                                                  // 输出通道

            if (!int.TryParse(suffix, out outNo)) return;               // 转换整数

            int state = GetButtonUiState(b);                            // GetButtonUiState

            Dictionary<int, int> cache = GetCardOutputCache();          // GetCardOutputCache

            try                                                         // try 块
            {
                if (state == 0)                                         // state == 0，按钮未按下
                {
                    IODLL.WriteOutput(io.CardNo, outNo, 0);             // 调用 dmc1c80.d1c80_write_outbit
                    b.Image = Properties.Resources.io1;                 // 图片更新
                    b.Tag = 1;                                          // Tag 属性设置 true
                }
                else                                                    // state == 1，按钮按下
                {
                    IODLL.WriteOutput(io.CardNo, outNo, 1);             // 调用 dmc1c80.d1c80_write_outbit
                    b.Image = Properties.Resources.io;                  // 图片更新
                    b.Tag = 0;                                          // Tag 属性设置 false
                }

                int newState = GetButtonUiState(b);                     // GetButtonUiState
                outputStates[outNo] = newState;                         // 更新 outputStates，UI 界面读取内存区
                cache[outNo] = newState;                                // 更新 cache，数据缓存区，避免频繁读取硬件 IO 状态
            }
            catch (Exception ex)                                        // 异常捕获
            {
                MessageBox.Show("输出控制失败：" + ex.Message);          // 弹窗控制
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)   // OnFormClosing
        {
            SaveOutputStates();                                         // 保存输出状态
            refreshTimer.Stop();                                        // 定时器，关闭
            refreshTimer.Dispose();                                     // 定时器，释放内存
            base.OnFormClosing(e);                                      // 窗体控件，释放内存
        }
    }
}