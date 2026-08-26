using FlightLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace InterfazGrafica
{

    public partial class DistanciaForm : Form
    {
        public DistanciaForm(FlightPlan vueloSeleccionado, FlightPlan[] todosLosVuelos)
        {
            InitializeComponent();

            this.Text = $"Distancias desde {vueloSeleccionado.GetId()}";
            this.Width = 500;
            this.Height = 400;

            FlowLayoutPanel flowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(10)
            };

            foreach (var vueloOtro in todosLosVuelos)
            {
                if (vueloOtro == vueloSeleccionado) continue;

                double dx = vueloSeleccionado.GetCurrentPosition().GetX() - vueloOtro.GetCurrentPosition().GetX();
                double dy = vueloSeleccionado.GetCurrentPosition().GetY() - vueloOtro.GetCurrentPosition().GetY();
                double distancia = Math.Sqrt(dx * dx + dy * dy);

                Label label = new Label
                {
                    Text = $"A {vueloOtro.GetId()}: {distancia:F2} km.",
                    AutoSize = true,
                    Font = new System.Drawing.Font("Segoe UI", 12),
                    Margin = new Padding(0, 0, 0, 10)
                };
                flowPanel.Controls.Add(label);
            }

            this.Controls.Add(flowPanel);
        }

        private void DistanciaForm_Load(object sender, EventArgs e)
        {

        }
    }
}


