using csdmc1c80;
using Project.DLL;
using System;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Project.UI
{
    public partial class MotionForm : Form
    {
        // MotionForm 类，全局变量
        private readonly Axis axis = new Axis();    // Axis 对象
        private readonly int cardIndex;             // 板卡索引
        private readonly ushort cardNo;             // 板卡序号

        public MotionForm(int cardIndex)            // 构造函数，默认对象创建自动调用
        {
            this.cardIndex = cardIndex;             // 板卡索引赋值
            this.cardNo = CardAxis.ToCardNo(cardIndex); // 板卡序号赋值
            InitializeComponent();                  // 窗体组件初始化
            Text = "运动控制 - 卡" + cardNo;         // 文本设置
            Axis.Minimum = 0;                       // 轴索引最小值，默认值 0
            Axis.Maximum = CardAxis.AxesPerCard - 1;// 轴索引最大值，默认值 12-1
            Axis.Value = 0;                         // 本地轴号，默认值 0
            label3.Text = string.Empty;             // 控制信息文本，初始化空值
            timer1.Start();                         // 定时器开启，触发回调函数，实时采集下位机的数据，刷新上位机的界面参数
        }

        private ushort GetLocalAxisFromUI()         // 获取当前本地轴号
        {
            return (ushort)Axis.Value;              // 读取 Axis.Value
        }

        private ushort GetGlobalAxisFromUI()        // 获取当前全局轴号
        {
            return CardAxis.ToGlobalAxis(cardIndex, GetLocalAxisFromUI());  // 调用 CardAxis.ToGlobalAxis，传入参数 板卡序号 cardIndex，本地轴号 GetLocalAxisFromUI()
        }

        private void ReadParamsFromUI()                                     // 读取参数
        {
            axis.AxisNumber = GetGlobalAxisFromUI();                        // 获取全局轴号
            axis.MinVel = double.Parse(Start_speed.Text);                   // 设置轴最小速度
            axis.MaxVel = double.Parse(Max_speed.Text);                     // 设置轴最大速度
            axis.Tac = double.Parse(Tacc.Text);                             // 设置轴T型加速度
            axis.Distance = int.Parse(Dist_pos.Text);                       // 设置轴目标距离
            axis.STac = double.Parse(S_Tacc.Text);                          // 设置轴S型加速度
            axis.Direction = CW.Checked ? 1 : -1;                           // 方向控制
            axis.MotionMode = T_Type.Checked ? 0 : 1;                       // 运动类型
        }

        private void button1_Click(object sender, EventArgs e)              // 启动
        {
            try
            {
                ReadParamsFromUI();                                         // 读取界面参数

                int sendDist = axis.Direction * axis.Distance;              // 轴运动方向 * 轴运动距离
                label3.Text = string.Format(
                    "将发送: 本卡轴={0} 全局轴={1} 方向={2} 距离={3} 实际dist={4} 模式={5}",
                    GetLocalAxisFromUI(), axis.AxisNumber, axis.Direction, axis.Distance, sendDist,
                    axis.MotionMode == 0 ? "T" : "S");                      // 文本信息，将发送: 本卡轴={0} 全局轴={1} 方向={2} 距离={3} 实际dist={4} 模式={5}

                if ((Control.ModifierKeys & Keys.Control) == Keys.Control)  // 判断 Ctrl 键是否按下
                {
                    ThreadPool.QueueUserWorkItem(_ =>                       // RunDirectionDiagnostic，添加至线程池，后台进行运行方向诊断，防止阻塞 UI 线程
                    {
                        string log = RunDirectionDiagnostic(axis.AxisNumber, axis.Distance);    // 调用 RunDirectionDiagnostic，返回 log 日志信息
                        try
                        {
                            BeginInvoke((Action)(() => MessageBox.Show(log, "方向诊断结果")));   // BeginInvoke 返回 UI 线程，弹窗控制
                        }
                        catch
                        {
                        }
                    });
                    return;                                                                     // 防止后续代码继续执行
                }

                bool ok = AxisDLL.MoveAbsolute(axis);                        // 调用 AxisDLL.MoveAbsolute，发送绝对运动指令
                MessageBox.Show(ok ? "运动指令发送成功" : "运动指令发送失败");  // 弹窗控制
            }
            catch (Exception ex)                                             // 异常捕获
            {
                MessageBox.Show("输入格式错误或异常：" + ex.Message);          // 弹窗控制
            }
        }

        private bool WaitForStop(ushort axisNo, int timeoutMs)               // WaitForStop，检查等待停止判断
        {
            int waited = 0;                                                  // waited，循环控制变量
            const double speedEpsilon = 1e-6;                                // 速度微小值

            // 默认，采用检测速度至 limit plus 0 附近，判断是否停止成功
            try
            {
                while (waited < timeoutMs)                                      // while 循环
                {
                    try
                    {
                        double spd = dmc1c80.d1c80_read_current_speed(axisNo);  // 读取当前速度
                        if (Math.Abs(spd) < speedEpsilon) return true;          // 返回 true
                    }
                    catch (Exception ex)                                        // 异常捕获
                    {
                        if (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is MissingMethodException)    // 倘若出现 DllNotFoundException(动态库无法加载异常)、EntryPointNotFoundException(动态库加载，函数进入点未找到异常)、MissingMethodException(错误方法异常)，则回退至位置检测是否更新，判断是否停止成功
                            goto PositionFallback;                              // 流程跳转至 PositionFallback
                    }

                    Thread.Sleep(50);                                           // 线程休眠 Thread.Sleep(50)
                    waited += 50;                                               // waited，控制读取频率
                }

                return false;                                                   // 返回 false
            }
            catch
            {
            }

            PositionFallback:                                                  // 跳转标志
            try
            {
                const int stableThreshold = 3;                                 // 持续检测阈值控制数值，判断是否检测有效
                int stableCount = 0;                                           // 持续检测计数器
                int lastPos = dmc1c80.d1c80_get_position(axisNo);              // 获取更新位置

                while (waited < timeoutMs)                                     // while 循环
                {
                    Thread.Sleep(100);                                         // 线程休眠
                    waited += 100;                                             // waited，控制读取频率

                    int pos = dmc1c80.d1c80_get_position(axisNo);              // dmc1c80.d1c80_get_position，读取当前轴位置
                    if (pos == lastPos)                                        // (pos == lastPos)
                    {
                        stableCount++;                                         // 持续检测计数器，自增更新
                        if (stableCount >= stableThreshold) return true;       // 返回 true
                    }
                    else                                                       // 不满足 (pos == lastPos)
                    {
                        stableCount = 0;                                       // stableCount 置零
                        lastPos = pos;                                         // lastPos = pos，更新 lastPos
                    }
                }
            }
            catch
            {
            }

            return false;                                                      // 返回 false
        }

        private string RunDirectionDiagnostic(ushort axisNo, int distance)                          // 运行方向诊断
        {
            var sb = new StringBuilder();                                                           // 创建字符串控件对象
            try
            {
                int pos0 = dmc1c80.d1c80_get_position(axisNo);                                      // 获取轴当前位置
                sb.AppendLine("起始位置: " + pos0);                            // 追加起始位置信息

                sb.AppendLine("发送 +" + distance + " 到全局轴 " + axisNo);                          // 追加发送信息
                dmc1c80.d1c80_pmove(axisNo, distance, 0);                                           // 调用 dmc1c80.d1c80_pmove，运动偏移，正向
                WaitForStop(axisNo, 8000);                                                          // 调用 WaitForStop，判断轴是否停止
                int pos1 = dmc1c80.d1c80_get_position(axisNo);                                      // 调用 dmc1c80.d1c80_get_position，获取轴当前位置
                sb.AppendLine("正向后位置: " + pos1 + "  增量: " + (pos1 - pos0));                   // 追加调用结果位置信息

                Thread.Sleep(200);                                                                  // 线程休眠

                sb.AppendLine("发送 -" + distance + " 到全局轴 " + axisNo);                          // 追加发送信息
                dmc1c80.d1c80_pmove(axisNo, -distance, 0);                                          // 调用 dmc1c80.d1c80_pmove，运动偏移，负向
                WaitForStop(axisNo, 8000);                                                          // 调用 WaitForStop，判断轴是否停止
                int pos2 = dmc1c80.d1c80_get_position(axisNo);                                      // 调用 dmc1c80.d1c80_get_position，获取轴当前位置
                sb.AppendLine("反向后位置: " + pos2 + "  增量: " + (pos2 - pos1));                   // 追加调用结果位置信息

                if (pos1 - pos0 > 0 && pos2 - pos1 < 0)
                    sb.AppendLine("结论：正负脉冲映射正常（正为增加，负为减少）。");                    // 追加正负脉冲判断逻辑信息，正常
                else if (pos1 - pos0 > 0 && pos2 - pos1 > 0)
                    sb.AppendLine("结论：两次移动方向相同，请检查控制器文档或 pulse/dir 模式。");       // 追加正负脉冲判断逻辑信息，两次移动方向相同
                else if (pos1 - pos0 < 0 && pos2 - pos1 > 0)
                    sb.AppendLine("结论：正/负被颠倒，可在软件中反转方向或调整驱动设置。");             // 追加正负脉冲判断逻辑信息，正负逻辑颠倒
                else
                    sb.AppendLine("结论：异常结果，请检查硬件/驱动和接线。");                          // 逻辑异常，检查硬件、驱动、接线
            }
            catch (Exception ex)                                                                    // 异常捕获
            {
                sb.AppendLine("诊断异常: " + ex.Message);                                            // 弹窗控制
            }

            return sb.ToString();
        }

        private void CW_CheckedChanged(object sender, EventArgs e)          // 正向脉冲方向
        {
            axis.Direction = 1;                                             // 设置 axis.Direction = 1
        }

        private void CCW_CheckedChanged(object sender, EventArgs e)         // 负向脉冲方向
        {
            axis.Direction = -1;                                            // 设置 axis.Direction = -1
        }

        private void T_Type_CheckedChanged(object sender, EventArgs e)      // 运动类型，T型加减速
        {
            axis.MotionMode = 0;                                            // 设置 axis.MotionMode = 0
        }

        private void S_Type_CheckedChanged(object sender, EventArgs e)      // 运动类型，S型加减速
        {
            axis.MotionMode = 1;                                            // 设置 axis.MotionMode = 1
        }

        private void button3_Click(object sender, EventArgs e)              // 急停
        {
            try
            {
                dmc1c80.d1c80_emg_stop();                                   // 调用 dmc1c80.d1c80_emg_stop
            }
            catch (Exception ex)                                            // 异常捕获
            {
                MessageBox.Show("急停失败：" + ex.Message);                  // 弹窗控制
            }
        }

        private void button2_Click(object sender, EventArgs e)              // 减速停止
        {
            try
            {
                ReadParamsFromUI();                                         // 调用 ReadParamsFromUI，读取界面参数
                dmc1c80.d1c80_decel_stop(axis.AxisNumber, 0);               // 调用 dmc1c80.d1c80_decel_stop
            }
            catch (Exception ex)                                            // 异常捕获
            {
                MessageBox.Show("减速停失败：" + ex.Message);                // 弹窗控制
            }
        }

        private void button4_Click(object sender, EventArgs e)              // 位置清零
        {
            try
            {
                ReadParamsFromUI();                                         // 调用 ReadParamsFromUI，读取界面参数
                dmc1c80.d1c80_set_position(axis.AxisNumber, 0);             // 调用 dmc1c80.d1c80_set_position
            }
            catch (Exception ex)                                            // 异常捕获
            {
                MessageBox.Show("位置清零失败：" + ex.Message);              // 弹窗控制
            }
        }

        private void timer1_Tick(object sender, EventArgs e)                // 时间触发，读取刷新界面参数信息
        {
            try
            {
                ushort globalAxis = GetGlobalAxisFromUI();                     // 全局轴号
                label3.Text = "本卡轴" + GetLocalAxisFromUI()               
                    + "  运行速度：" + dmc1c80.d1c80_read_current_speed(globalAxis)
                    + "  当前位置：" + dmc1c80.d1c80_get_position(globalAxis);  // 返回信息，本卡轴n  当前运行速度：xx  当前位置：xx
            }
            catch
            {
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)       // 资源释放
        {
            timer1.Stop();                                                  // 定时器关闭
            base.OnFormClosing(e);                                          // 窗体关闭，释放内存资源
        }
    }
}
