using UnityEngine;

public sealed partial class GalleryReader {
 ReturnSlip receipt;
 bool atReceipt;
 internal bool AtReceipt=>atReceipt;
 void ReceiptView(){
  if(Event.current.type==EventType.Repaint)
   receipt.DrawWriting(new Rect(-640,-223,672,448));
  const float x=109,w=513;
  Write(Local("探视申请回执","Visit Request Receipt"),x,-166,w,47,true);
  Write(Local("案号","Case"),x,-55,127,25);
  Write("Y–07",x+143,-55,w-143,30,true);
  Write(Local("状态","Status"),x,13,127,25);
  Write(Local("三次未获批准","Denied three times"),x+143,13,w-143,30,true);
  Write(Local("时间","Time"),x,81,127,25);
  Write(Local("离岗登记前","Before departure was logged"),x+143,81,w-143,28);
  SharedKeys(true);
 }
}
