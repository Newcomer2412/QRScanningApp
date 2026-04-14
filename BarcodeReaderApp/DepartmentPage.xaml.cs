using Microsoft.Maui.Controls;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using BarcodeReaderApp.Models;
using BarcodeReaderApp.Services;

namespace BarcodeReaderApp
{
    public partial class DepartmentPage : ContentPage
    {
        private readonly DatabaseService _dbService;
        public ObservableCollection<DepartmentItem> Departments { get; set; } = new ObservableCollection<DepartmentItem>();
        public ObservableCollection<TeamMemberItem> Members { get; set; } = new ObservableCollection<TeamMemberItem>();

        public DepartmentPage()
        {
            InitializeComponent();
            _dbService = new DatabaseService();
            lstDepartments.ItemsSource = Departments;
            lstMembers.ItemsSource = Members;
            LoadDepartments();
        }

        private void LoadDepartments()
        {
            Departments.Clear();
            var depts = _dbService.GetDepartments();
            foreach (var dept in depts) Departments.Add(dept);

            pckManageDept.ItemsSource = depts.Select(d => d.Name).ToList();
        }

        private void BtnAddDept_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNewDept.Text)) return;
            var newDept = new DepartmentItem { Name = txtNewDept.Text.Trim() };
            _dbService.InsertDepartment(newDept);
            LoadDepartments();
            txtNewDept.Text = string.Empty;
        }

        private void BtnDeleteDept_Click(object sender, EventArgs e)
        {
            if ((sender as Button)?.CommandParameter is DepartmentItem dept)
            {
                _dbService.DeleteDepartment(dept);
                LoadDepartments();
                Members.Clear(); // 부서 삭제 시 아래쪽 팀원 리스트도 초기화
                pckManageDept.SelectedIndex = -1;
            }
        }

        // 특정 부서가 선택되었을 때 해당 팀원 목록 불러오기
        private void PckManageDept_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (pckManageDept.SelectedIndex != -1)
            {
                txtNewMember.IsEnabled = true;
                btnAddMember.IsEnabled = true;
                LoadMembers(pckManageDept.SelectedItem.ToString());
            }
            else
            {
                txtNewMember.IsEnabled = false;
                btnAddMember.IsEnabled = false;
            }
        }

        private void LoadMembers(string deptName)
        {
            Members.Clear();
            foreach (var member in _dbService.GetMembersByDepartment(deptName))
            {
                Members.Add(member);
            }
        }

        private void BtnAddMember_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNewMember.Text) || pckManageDept.SelectedIndex == -1) return;
            var newMember = new TeamMemberItem
            {
                DepartmentName = pckManageDept.SelectedItem.ToString(),
                MemberName = txtNewMember.Text.Trim()
            };
            _dbService.InsertTeamMember(newMember);
            Members.Add(newMember);
            txtNewMember.Text = string.Empty;
        }

        private void BtnDeleteMember_Click(object sender, EventArgs e)
        {
            if ((sender as Button)?.CommandParameter is TeamMemberItem member)
            {
                _dbService.DeleteTeamMember(member);
                Members.Remove(member);
            }
        }
    }
}