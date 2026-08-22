using csdmc1c80;
using Project.UI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Project
{
    public partial class MainForm : Form
    {
        // MainForm 窗口类，全局变量
        private int selectedCardIndex = -1;                     // 选择板卡索引
        private Panel selectedCardPanel = null;                 // 板卡面板变量
        private List<bool> cardConnected = new List<bool>();    // 板卡连接标志数组
        private bool boardInitialized = false;                  // 板卡初始化标志
        private bool hardwareAvailable = false;                 // 硬件可用标志
        private int cardCount = 0;                              // 板卡计数器

        public MainForm()                                       // 构造函数，默认初始化 MainForm 界面
        {
            InitializeComponent();                              // 窗体组件初始化
        }

        // 缺点：函数名称，定义不清晰
        private void button1_Click(object sender, EventArgs e)          // 作用：重新连接 | 断开连接
        {
            if (selectedCardIndex < 0 || selectedCardPanel == null)     // selectedCardIndex < 0 || selectedCardPanel == NULL
            {
                MessageBox.Show("请先选择一个控制卡。");                  // 弹窗控制
                return;                                                 // 返回
            }

            if (selectedCardIndex >= cardConnected.Count)               // selectedCardIndex >= cardConnected.Count，卡索引超出索引范围
            {
                MessageBox.Show("所选卡索引超出范围。");                  // 弹窗控制
                return;                                                 // 返回
            }

            // 当前是已连接 -> 执行断开操作
            if (cardConnected[selectedCardIndex])                       // 检查是否连接成功
            {
                if (hardwareAvailable)                                  // 检查硬件是否可用，成功，则可以执行断开操作
                {
                    try
                    {
                        dmc1c80.d1c80_board_reset((ushort)selectedCardIndex);   // dmc1c80.d1c80_board_reset，作用：停止所有运动、清除错误状态、恢复初始设置、重置通信
                    }
                    catch (Exception ex)                                        // 捕获异常
                    {
                        MessageBox.Show("硬件断开失败：" + ex.Message);          // 弹窗控制
                        return;                                                 // 返回
                    }
                }

                cardConnected[selectedCardIndex] = false;                                   // 断开连接标记设置 false

                // 更新该卡面板图片为断开图 Card1
                var pb = selectedCardPanel.Controls.OfType<PictureBox>().FirstOrDefault();  // 获取第一个 PictureBox 类型，即 鼠标点击图标控件
                if (pb != null)                                                             // (pb != null)
                {
                    try                                                                     // try 块
                    {
                        pb.Image = Properties.Resources.Card1;                              // 更新面板控件图片，断开
                    }
                    catch                                                                   // catch 块
                    {
                        pb.Image = null;                                                    // 更新面板控件图片，null
                        pb.BackColor = Color.LightGray;                                     // 设置面板控件颜色，浅灰
                    }
                }

                // 修改主断开按钮为“重新连接”样式
                try
                {
                    button1.Image = Properties.Resources.Connect;                           // 更新按钮控件图片，设置重新连接
                }
                catch
                {
                    // 保持原样
                }
                button1.Text = "重新连接";                                                  // 更新按钮控件文本，设置重新连接

                MessageBox.Show("已断开 DMC1C80-" + GetCardNo(selectedCardIndex) + "。");   // 弹窗控制
            }
            else
            {
                cardConnected[selectedCardIndex] = true;                                    // 重新连接标记设置 false

                // 恢复该卡面板图片为连接图 Card
                var pb = selectedCardPanel.Controls.OfType<PictureBox>().FirstOrDefault();  // 获取第一个 PictureBox 类型，即 鼠标点击图标控件
                if (pb != null)                                                             // (pb != null)
                {
                    try                                                                     // try 块
                    {
                        pb.Image = Properties.Resources.Card;                               // 更新面板控件图片，连接
                    }
                    catch
                    {
                        pb.Image = null;                                                    // 更新面板控件图片，null
                        pb.BackColor = Color.LightGray;                                     // 设置面板控件颜色，浅灰
                    }
                }

                // 恢复主断开按钮为“断开连接”样式
                try
                {
                    // 资源里有中文名的断开连接图标
                    button1.Image = Properties.Resources.断开连接;                          // 更新按钮控件图片，设置断开连接
                }
                catch
                {
                    // 兜底：不改图片
                }
                button1.Text = "断开连接";                                                  // 更新按钮控件文本，设置重新连接

                MessageBox.Show("已重新连接 DMC1C80-" + GetCardNo(selectedCardIndex) + "。");// 弹窗控制
            }
        }

        // 缺点：函数名称，定义不清晰
        private void button4_Click(object sender, EventArgs e)          // 作用：IO信号测试|检查，比如：观察输入信号，观察|控制输出信号
        {
            int index;                                                  // 局部变量 index，携带板卡号
            if (!EnsureCardSelected(out index))                         // 板卡检查，out 参数 index 返回
                return;                                                 // 失败，return

            IOForm iOForm = new IOForm(GetCardNo(index));               // 创建 IO窗口，传入板卡索引
            iOForm.Text = "运动状态 - 卡" + GetCardNo(index);            // IO窗口标签文本打印信息
            iOForm.Show();                                              // 显示IO窗口
        }

        // 缺点：函数名称，定义不清晰
        private void button5_Click(object sender, EventArgs e)          // 作用：运动控制，比如：轴初速度、轴运行速度、加速度等参数设置
        {
            int index;                                                  // 局部变量 index，携带板卡号
            if (!EnsureCardSelected(out index))                         // 板卡检查，out 参数 index 返回
                return;                                                 // 失败，return

            MotionForm motionForm = new MotionForm(index);              // 创建运动窗口，传入板卡索引
            motionForm.Show();                                          // 显示运动窗口
        }

        private bool EnsureCardSelected(out int cardIndex)              // 板卡选择检查，是否选择、是否断联
        {
            cardIndex = selectedCardIndex;                              // cardIndex 返回 selectedCardIndex 值

            if (selectedCardIndex < 0)                                  // 初始化上电，默认 selectedCardIndex = -1
            {
                MessageBox.Show("请先选择一个控制卡。");                  // 弹窗提示
                return false;                                           // 返回 false，表示控制卡未选择
            }                                                           // 默认选择板卡操作成功，selectedCardIndex 值范围处于 0-4

            if (selectedCardIndex < cardConnected.Count && !cardConnected[selectedCardIndex])   // 当前板卡处于有效索引范围之内，并且当前板卡处于未连接状态，表达式值 true
            {
                MessageBox.Show("该卡已断开，无法操作。");                // 弹窗提示
                return false;                                           // 返回 false，表示控制卡某种原因断开连接
            }

            return true;                                                // 返回 true，板卡选择检查成功
        }

        private static ushort GetCardNo(int cardIndex)                  // 获取板卡索引
        {
            return CardAxis.ToCardNo(cardIndex);                        // 调用静态类 CardAxis.ToCardNo 方法
        }

        private void MainForm_Load(object sender, EventArgs e)          // 程序主界面加载
        {
            init();                                                     // 调用 init()
        }

        public void init()                                              // init() 函数
        {
            try                                                         // try 块
            {
                if (!boardInitialized)                                  // 板卡未初始化
                {
                    try                                                 // try 块
                    {
                        cardCount = dmc1c80.d1c80_board_init();         // dmc1c80.d1c80_board_init，板卡初始化
                        if (cardCount > 0)                              // cardCount > 0
                        {
                            boardInitialized = true;                    // 设置板卡初始化成功标志
                            hardwareAvailable = true;                   // 设置硬件初始化成功标志
                        }
                        else
                        {
                            hardwareAvailable = true;                   // 设置硬件初始化成功标志
                            MessageBox.Show("未找到控制卡！请检查驱动、dmc1c80.dll 是否与 exe 同目录。");   // 弹窗控制
                            return;                                     // 返回
                        }
                    }
                    catch (DllNotFoundException)                        // DllNotFoundException，设置硬件初始化失败标志
                    {
                        cardCount = 4;
                        hardwareAvailable = false;
                    }
                    catch (EntryPointNotFoundException)                 // EntryPointNotFoundException，设置硬件初始化失败标志
                    {
                        cardCount = 4;
                        hardwareAvailable = false;
                    }
                    catch (BadImageFormatException)                     // BadImageFormatException，设置硬件初始化失败标志
                    {
                        cardCount = 4;
                        hardwareAvailable = false;
                        MessageBox.Show(
                            "无法加载 dmc1c80.dll（位数不匹配 0x8007000B）。\r\n\r\n" +
                            "exe 与 dll 必须同为 64 位或同为 32 位。\r\n" +
                            "在 64 位 Windows 上请使用 Any CPU 编译，并复制 SDK 里 x64 目录下的 dmc1c80.dll。\r\n\r\n" +
                            "当前将进入模拟模式（显示 4 张卡）。",
                            "DLL 加载提示",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);                    // 弹窗控制
                    }
                    catch (Exception ex)                                // Exception ex，异常
                    {
                        MessageBox.Show("板卡初始化失败：" + ex.Message);// 弹窗控制
                        return;                                         // 返回
                    }
                }

                if (cardCount <= 0)                                     // cardCount <= 0
                {
                    MessageBox.Show("未找到控制卡！");                   // 弹窗控制
                    return;                                             // 返回
                }

                if (hardwareAvailable)                                  // 硬件初始化成功
                {
                    try
                    {
                        dmc1c80.d1c80_get_lib_version();                // 获取板卡版本
                    }
                    catch
                    {
                                                                        // 读版本失败不影响后续使用
                    }
                    MessageBox.Show("初始化成功！找到控制卡数量：" + cardCount);    // 弹窗控制
                }
                else
                {
                    MessageBox.Show("模拟模式（未检测到硬件），显示 " + cardCount + " 张卡。"); // 弹窗控制
                }

                CreateCardControls(cardCount);                          // 创建板卡控件，传入参数 板卡数量
            }
            catch (Exception ex)                                        // 捕获异常
            {
                MessageBox.Show("界面初始化异常：" + ex.Message);        // 弹窗控制
            }
        }

        /// <summary>
        /// 在 panel1 下生成若干卡显示控件，每个为一个小 Panel，包含上方名称和下方 PictureBox。
        /// 第一个控件显示为 DMC1C80-0，卡号与 API 均为 0 起算。
        /// </summary>
        /// <param name="cardCount"></param>
        private void CreateCardControls(int cardCount)                  // 创建板卡控件
        {
            if (cardCount <= 0) return;                                 // 返回

            // 取消之前的选择
            selectedCardIndex = -1;
            selectedCardPanel = null;
            cardConnected.Clear();

            // 保留 panel1 内的 label1（状态说明），移除其它运行时添加的控件
            List<Control> toRemove = new List<Control>();               // 控件列表 toRemove
            foreach (Control c in panel1.Controls)                      // foreach 循环
            {
                if (c != label1)                                        // (c != label1)
                    toRemove.Add(c);                                    // 控件列表 toRemove，添加符合条件的控件
            }
            foreach (var c in toRemove)                                 // foreach 循环
                panel1.Controls.Remove(c);                              // 移除控件

            int cardWidth = 150;                                        // 板卡控件宽度
            int cardHeight = 160;                                       // 板卡控件高度
            int margin = 8;                                             // 板卡控件边距
            int startX = 10;                                            // 起始点 X
            int startY = 10;                                            // 起始点 Y

            for (int i = 0; i < cardCount; i++)                         // 设置控制板卡内部组件布局
            {
                string cardName = "DMC1C80-" + i;                       // 板卡名称

                // 板卡
                Panel cardPanel = new Panel();                          // 动态，创建板卡控件
                cardPanel.Name = cardName;                              // 控件名称，赋值板卡名称
                cardPanel.Size = new Size(cardWidth, cardHeight);       // 控件尺寸
                cardPanel.BorderStyle = BorderStyle.FixedSingle;        // 控件边界样式
                cardPanel.Location = new Point(startX + i * (cardWidth + margin), startY);  // 控件布局位置
                cardPanel.Tag = i;                                      // 控件索引，便于识别

                // 名称标签（置顶并水平居中）
                Label lbl = new Label();                                // 动态，创建标签控件
                lbl.Name = cardName + "_Label";                         // 标签控件名称
                lbl.Text = cardName;                                    // 标签文本
                lbl.AutoSize = true;                                    // 标签尺寸自适应
                Size textSize = TextRenderer.MeasureText(lbl.Text, lbl.Font);   // 返回标签文本尺寸
                lbl.Location = new Point((cardWidth - textSize.Width) / 2, 6);  // 标签位置

                // 图片框（置于标签下方并水平居中）
                PictureBox pb = new PictureBox();                       // 创建图片控件
                pb.Name = cardName + "_Picture";                        // 图片控件名称
                pb.Size = new Size(96, 96);                             // 图片控件尺寸
                pb.SizeMode = PictureBoxSizeMode.Zoom;                  // 图片尺寸类型
                int pbY = lbl.Location.Y + textSize.Height + 6;         // 图片高度位置
                pb.Location = new Point((cardWidth - pb.Width) / 2, pbY);   // 图片空间按位置

                // 初始化：卡默认已连接，使用 Resources.Card
                cardConnected.Add(true);                                // 默认设置，板卡连接
                try
                {
                    pb.Image = Properties.Resources.Card;               // 图片控件，映射图片
                }
                catch
                {
                    pb.BackColor = Color.LightGray;                     // 图片控件，背景颜色设置浅灰
                }

                // 绑定点击事件，点击任意部位都选中该卡
                cardPanel.Click += Card_Click;                          // 点击板卡控件，触发回调函数
                lbl.Click += Card_Click;                                // 点击标签控制，触发回调函数
                pb.Click += Card_Click;                                 // 点击图片控件，触发回调函数

                cardPanel.Controls.Add(lbl);                            // 添加标签控件，父类属于 Panel
                cardPanel.Controls.Add(pb);                             // 添加图片控件，父类属于 Panel

                panel1.Controls.Add(cardPanel);                         // 添加板卡控件
            }

            // 把状态说明 label 放到最下方并置顶显示
            label1.Location = new Point(14, Math.Max(panel1.Height - label1.Height - 6, startY + cardHeight + 4));  // 状态说明标签控件，位置
            label1.BringToFront();                                      // 状态说明标签，分层置顶显示

            // 缺点：按钮名称，定义不清晰
            button4.Enabled = true;                                     // 保持按钮可用
            button5.Enabled = true;                                     // 保持按钮可用

            // 默认主断开按钮文字/图标为“断开连接”
            try
            {
                button1.Image = Properties.Resources.断开连接;          // 按钮控件，映射图片
            }
            catch { }
            button1.Text = "断开连接";                                  // 按钮控件，文本设置
        }

        // 点击卡片统一处理（添加到类中）
        private void Card_Click(object sender, EventArgs e)             // 绑定事件，回调函数
        {
            Control clicked = sender as Control;                        // 类型转换，控件定义
            Panel panel = null;                                         // 面板定义

            if (clicked is Panel)                                       // clicked is Panel
                panel = (Panel)clicked;                                 // 强制类型转换
            else if (clicked.Parent is Panel)                           // clicked.Parent is Panel
                panel = (Panel)clicked.Parent;                          // 强制类型转换

            if (panel == null) return;                                  // panel == null，返回
            if (!(panel.Tag is int)) return;                            // (!(panel.Tag is int))，返回

            int idx = (int)panel.Tag;                                   // 获取 panel 索引
            SelectCard(idx, panel);                                     // 调用 SelectCard 函数，更新控件图片
        }

        // 设置选中视觉与索引，并根据选中卡状态更新 button1 文本/图片
        private void SelectCard(int index, Panel panel)                 // 更新控件图片
        {
            if (selectedCardPanel != null && selectedCardPanel != panel)// selectedCardPanel != panel，则恢复之前面板外观
            {
                // 恢复之前面板外观
                selectedCardPanel.BackColor = SystemColors.Control;     // 恢复之前面板外观
            }

            selectedCardIndex = index;                                  // 设置面板索引
            selectedCardPanel = panel;                                  // 设置面板控件

            // 高亮当前选中（修改为你喜欢的样式）
            selectedCardPanel.BackColor = Color.LightSteelBlue;         // 面板外观，设置亮色

            // 根据所选卡的连接状态调整主断开按钮外观和文字
            bool connected = true;                                      // 默认 connected 设置 true
            if (index < cardConnected.Count)                            // 索引未超限制
                connected = cardConnected[index];                       // 连接状态 connected，设置 cardConnected 数组状态

            if (connected)                                              // connected 为 true 分支
            {
                try
                {
                    button1.Image = Properties.Resources.断开连接;      // 图片映射，断开连接
                }
                catch { }
                button1.Text = "断开连接";                              // 按钮，文本设置
            }
            else                                                       // connected 为 false 分支
            {
                try
                {
                    button1.Image = Properties.Resources.Connect;     // 图片映射，重新连接
                }
                catch { }
                button1.Text = "重新连接";                             // 按钮，文本设置
            }
        }

        // 缺点：函数名称，定义不清晰
        private void button2_Click(object sender, EventArgs e)          // 重新初始化
        {
            if (boardInitialized && hardwareAvailable)                  // 板卡初始化成功 && 硬件初始化成功
            {
                try
                {
                    dmc1c80.d1c80_board_close();                        // 尝试关闭板卡
                }
                catch
                {
                }
                boardInitialized = false;                               // 板卡初始化设置为 false
                cardCount = 0;                                          // 板卡计数器，清零
            }

            init();                                                     // 调用 init() 函数
        }

        protected override void OnFormClosing(FormClosingEventArgs e)   // 程序主界面关闭，释放内存资源
        {
            if (boardInitialized && hardwareAvailable)                  // 板卡初始化成功 && 硬件初始化成功
            {
                try
                {
                    dmc1c80.d1c80_board_close();                        // 尝试关闭板卡
                }
                catch
                {
                }
                boardInitialized = false;                               // 板卡初始化设置为 false
            }

            base.OnFormClosing(e);                                      // 关闭程序主界面，释放内存资源
        }
    }
}