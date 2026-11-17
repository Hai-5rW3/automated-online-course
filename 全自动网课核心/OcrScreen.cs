using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Media.Ocr;

namespace 全自动网课核心
{
    public interface IOcrScreen
    {
        Task<OcrResult> OcrScreen(Rectangle rect);
    }
}
