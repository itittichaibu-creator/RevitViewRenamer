<h1 align="center">🔍 Revit View Renamer</h1>

<p align="center">
  <strong>เครื่องมือสำหรับเปลี่ยนชื่อ View หลายรายการพร้อมกันใน Revit</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Revit%20API-2024-blue?style=for-the-badge&logo=autodesk" alt="Revit 2024">
  <img src="https://img.shields.io/badge/Language-C%23-239120?style=for-the-badge&logo=c-sharp" alt="C#">
  <img src="https://img.shields.io/badge/UI-WPF-512BD4?style=for-the-badge" alt="WPF">
</p>

---

## 💡 ภาพรวม (Overview)
Revit View Renamer เป็นปลั๊กอินสำหรับ Autodesk Revit 2024 ที่ช่วยลดเวลาและขั้นตอนในการเปลี่ยนชื่อ View ในโปรเจค โดยรองรับการค้นหาและแทนที่คำ (Find and Replace) และแสดงตัวอย่างชื่อใหม่ก่อนยืนยันการเปลี่ยนแปลง พร้อมแยกแยะชนิดของ View (View Type) อย่างชัดเจน

## ✨ ฟีเจอร์หลัก (Key Features)
- 🚀 **Batch Rename:** สามารถเลือกเปลี่ยนชื่อหลาย View ได้พร้อมกัน
- 🎯 **Find & Replace:** ค้นหาและแทนที่คำที่ต้องการในชื่อ View
- 🔄 **Live Preview:** แสดงผลตัวอย่างชื่อใหม่ก่อนกดรันคำสั่งจริง
- 🎨 **View Type Column:** แสดงชนิดของ View แต่ละรายการเพื่อการคัดกรองที่ง่ายขึ้น
- 🔍 **Live Search Filter:** ใช้ Wildcard ค้นหา View จากรายการทั้งหมดได้อย่างรวดเร็ว

## 🛠️ การติดตั้ง (Installation)
1. นำไฟล์ `.addin` และไฟล์ `.dll` ไปวางที่ `C:\ProgramData\Autodesk\Revit\Addins\2024`
2. เปิดโปรแกรม Revit 2024
3. กด `Always Load` เมื่อมีหน้าต่างแจ้งเตือนจากโปรแกรมตอนเปิด

## 🚀 วิธีใช้งาน (How to Use)
1. ไปที่แถบเมนู `BIMTools`
2. กดที่ปุ่ม `View Renamer`
3. พิมพ์คำที่ต้องการค้นหาและคำที่ต้องการแทนที่ (Find & Replace)
4. เลือกรายการ View ที่ต้องการเปลี่ยน
5. กดปุ่ม `Execute Rename`

## 🧑💻 ประวัติการพัฒนา (Development Log)
โปรเจกต์นี้มีไฟล์บันทึกการอัปเดต (`CHANGELOG.md`) (ใช้เป็นการภายใน) เพื่อใช้ติดตามฟีเจอร์และอัปเดตต่างๆ

---
*พัฒนาด้วย ❤️ เพื่อยกระดับการทำงานสาย BIM*
